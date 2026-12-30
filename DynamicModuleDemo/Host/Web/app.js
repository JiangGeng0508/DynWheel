import { renderer } from './render.js';
import { clamp } from './geometry.js';

const $ = (id) => document.getElementById(id);
const canvas = $('game'),
    guide = $('guide'),
    scenes = [...document.querySelectorAll('[data-scene]')];
const dots = [...document.querySelectorAll('#radar .star-dot')],
    sealDots = [...document.querySelectorAll('#radar .seal-dot')];
const held = new Set();
const controls = [
    'KeyW',
    'KeyS',
    'KeyA',
    'KeyD',
    'Space',
    'ShiftLeft',
    'ShiftRight',
    'ArrowUp',
    'ArrowDown',
    'ArrowLeft',
    'ArrowRight',
    'KeyR',
    'KeyE',
];
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
let graphics,
    world,
    player,
    pose,
    revision,
    pendingScene,
    busy = false,
    ended = false,
    lost = false;
let drag,
    stick,
    forward = 0,
    right = 0,
    turn = 0,
    tilt = 0,
    jump = false,
    interact = false,
    home = false,
    restart = false;
let clock = 0,
    last = 0,
    elapsed = 0,
    toastTimer,
    audio,
    sound = true,
    travel = 0;

function notify(text, duration = 2200) {
    $('toast').textContent = text;
    $('toast').hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => ($('toast').hidden = true), duration);
}

function stop(message) {
    ended = true;
    guide.close();
    $('hud').hidden = true;
    $('status').textContent = message;
    $('status').hidden = false;
}

function unlockSound() {
    if (!sound || !window.AudioContext) return;
    audio ??= new AudioContext();
    if (audio.state === 'suspended') audio.resume();
}

// Short procedural effects. No audio assets or network requests.
function effect(start, end, duration, gain, type = 'sine') {
    if (!sound || !audio) return;
    const wave = audio.createOscillator(),
        volume = audio.createGain(),
        t = audio.currentTime;
    wave.type = type;
    wave.frequency.setValueAtTime(start, t);
    wave.frequency.exponentialRampToValueAtTime(end, t + duration);
    volume.gain.setValueAtTime(gain, t);
    volume.gain.exponentialRampToValueAtTime(0.0001, t + duration);
    wave.connect(volume).connect(audio.destination);
    wave.start(t);
    wave.stop(t + duration);
}

function clearInput() {
    held.clear();
    drag = stick = null;
    forward = right = turn = tilt = 0;
    jump = interact = false;
    $('pad').firstElementChild.style.transform = '';
}
function choose(id) {
    clearInput();
    pendingScene = id;
}

function radar(p) {
    function place(node, dx, dz, distance) {
        const a = p.yaw;
        node.style.left = 50 + (dx * Math.cos(a) + dz * Math.sin(a)) * distance + '%';
        node.style.top = 50 + (-dx * Math.sin(a) + dz * Math.cos(a)) * distance + '%';
    }
    place($('north'), 0, -1, 45);
    world.stars.forEach(({ x, z }, i) => {
        dots[i].style.display = p.mask & (1 << i) ? 'none' : 'block';
        const dx = x - p.x,
            dz = z - p.z;
        place(dots[i], dx, dz, Math.min(2.06, 38 / Math.max(0.001, Math.hypot(dx, dz))));
    });
    world.seals.forEach(({ spot: { x, z } }, i) => {
        sealDots[i].style.display = p.sealMask & (1 << i) ? 'none' : 'block';
        const dx = x - p.x,
            dz = z - p.z;
        place(sealDots[i], dx, dz, Math.min(2.06, 32 / Math.max(0.001, Math.hypot(dx, dz))));
    });
}

function sealCount(mask) {
    return mask.toString(2).replaceAll('0', '').length;
}
function updateSealPrompt(p) {
    const prompt = $('prompt');
    if (!world?.seals?.length || !p) {
        prompt.hidden = true;
        return;
    }
    let nearest = null,
        distance = Infinity;
    world.seals.forEach((seal, i) => {
        if (p.sealMask & (1 << i)) return;
        const dx = seal.spot.x - p.x,
            dz = seal.spot.z - p.z,
            d = Math.hypot(dx, dz);
        if (d < distance) {
            nearest = { seal, distance: d };
            distance = d;
        }
    });
    if (!nearest || nearest.distance > 3.8) {
        prompt.hidden = true;
        return;
    }
    const required = nearest.seal.requiresStars ?? 0;
    const unlocked = (p.mask & required) === required;
    prompt.hidden = false;
    prompt.textContent = unlocked
        ? 'E　调查「' + nearest.seal.name + '」'
        : '「' + nearest.seal.name + '」　需要本境 ' + sealCount(required) + ' 枚星芒';
    prompt.classList.toggle('locked', !unlocked);
}

let regionVersion = -1,
    regionWarning = null,
    retryAfter = 0;
let activeRegions = {};
function streamingMap(next, stats) {
    const city = world.id === 'city';
    $('stream').hidden = !city;
    if (!city) return;
    const active = Object.keys(activeRegions);
    $('stream-count').textContent = active.length + ' / ' + world.regions.length;
    for (const area of world.regions) {
        const node = document.getElementById('map-' + area.id);
        const current = next.x >= area.minX && next.x <= area.maxX && next.z >= area.minZ && next.z <= area.maxZ;
        node.classList.toggle('active', Object.hasOwn(activeRegions, area.id));
        node.classList.toggle('current', current);
        node.title = area.name + (Object.hasOwn(activeRegions, area.id) ? ' · 已加载' : ' · 仅远景');
    }
    const marker = $('map-player');
    marker.style.left = (next.x + 120) / 240 * 100 + '%';
    marker.style.top = (next.z + 120) / 240 * 100 + '%';
    marker.style.transform = 'translate(-50%, -50%) rotate(' + next.yaw + 'rad)';
    $('stream-position').textContent = 'X ' + next.x.toFixed(1) + '　Z ' + next.z.toFixed(1) + ' m · 北 ↑';
    $('stream-counts').textContent = '加载 ' + stats.loads + '　释放 ' + stats.unloads;
    $('stream-resources').textContent = Object.values(activeRegions).reduce((n, a) => n + a.length, 0) +
        ' 个详细物件 · ' + stats.assets + ' 资产 / ' + stats.subscriptions + ' 订阅';
    $('stream-events').textContent = stats.recent.join('\n');
}
function accept(data) {
    if (data.error) {
        notify('切换失败，已保留当前场景。' + data.error, 6000);
        return;
    }
    const next = data.player;
    if (data.world) {
        world = data.world;
        activeRegions = data.regions ?? {};
        for (const node of document.querySelectorAll('.map-block')) node.remove();
        if (world.id === 'city') {
            $('stream').open = innerWidth > 780;
            for (const area of world.regions) {
                const node = document.createElement('div');
                node.id = 'map-' + area.id;
                node.className = 'map-block';
                node.style.left = (area.minX + 120) / 240 * 100 + '%';
                node.style.top = (area.minZ + 120) / 240 * 100 + '%';
                $('block-map').append(node);
            }
        }
        revision = data.revision;
        graphics.load(world, next, data.regions ?? {});
        pose = { ...next };
        $('name').textContent = world.style.name;
        for (const b of scenes) b.setAttribute('aria-pressed', String(b.dataset.scene === world.id));
        if (player) effect(410, 144, 0.49, 0.067, 'triangle');
        $('toast').hidden = true;
        elapsed = 0;
    } else if (player) {
        if (next.total > player.total) {
            effect(840, 1875, 0.53, 0.12);
            notify(
                next.total === 12
                    ? '十二枚星芒已集齐！可在手册中重新收集'
                    : next.mask === 7
                      ? '此境已集齐 · 选一处新风景吧'
                      : '拾得星芒  +1',
                next.total === 12 ? 6000 : 2100
            );
        } else if (next.sealTotal > player.sealTotal) {
            effect(260, 1180, 0.34, 0.1, 'triangle');
            const unlocked = next.masteryMask & ~player.masteryMask;
            notify(
                unlocked & 1 ? '传承解锁 · 风行：奔跑速度提升' :
                    unlocked & 2 ? '传承解锁 · 轻跃：跳跃高度提升' :
                        unlocked & 4 ? '传承解锁 · 引星：拾取范围提升' : '调查共鸣碑  +1',
                unlocked ? 4200 : 2100
            );
        } else if (!player.airborne && next.airborne) effect(122, 371, 0.24, 0.071);
        else if (player.airborne && !next.airborne) effect(143, 46, 0.19, 0.061, 'triangle');
        if (!next.airborne && next.speed > 1) {
            travel += Math.hypot(next.x - player.x, next.z - player.z);
            if (travel > 1.53) {
                travel = 0;
                effect(132, 59, 0.094, 0.038, 'triangle');
            }
        }
    }
    if (data.regions) {
        activeRegions = data.regions;
        if (!data.world) graphics.updateRegions(world, data.regions, data.regionVersion !== regionVersion + 1);
        regionVersion = data.regionVersion;
        const active = world.regions.filter((area) => Object.hasOwn(data.regions, area.id));
        $('loaded').hidden = !world.regions.length;
        $('loaded').textContent =
            '已加载 ' +
            active.length +
            ' / ' +
            world.regions.length +
            '　' +
            active.map((area) => area.name).join(' · ');
    }
    const area = world.regions.find((area) => next.z >= area.minZ && next.z <= area.maxZ &&
        next.x >= area.minX && next.x <= area.maxX);
    $('region').hidden = !area;
    $('region').textContent = area?.name ?? '';
    if (data.regionWarning && data.regionWarning !== regionWarning) notify(data.regionWarning);
    regionWarning = data.regionWarning;
    if (regionWarning) retryAfter = performance.now() + 1700;
    player = next;
    $('mission').textContent = next.mask === 7 ? '本境已集齐' : '收集星芒';
    $('score').textContent = next.mask.toString(2).replaceAll('0', '').length + ' / 3';
    $('seal-score').textContent = '碑 ' + sealCount(next.sealMask) + ' / 3';
    $('seal-total').textContent = next.sealTotal + ' / 12';
    const mastery = [next.masteryMask & 1 ? '风行' : '', next.masteryMask & 2 ? '轻跃' : '', next.masteryMask & 4 ? '引星' : '']
        .filter(Boolean);
    $('mastery').hidden = mastery.length === 0;
    $('mastery').textContent = mastery.length ? '传承 · ' + mastery.join('　') : '';
    $('total').textContent = next.total + ' / 12';
    $('restart').hidden = next.total !== 12;
    streamingMap(next, data.streaming);
    radar(player);
    updateSealPrompt(player);
}

async function post(path, data) {
    const response = await fetch(path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(data),
        signal: AbortSignal.timeout(7000),
    });
    if (!response.ok) throw Error('本地宿主返回 ' + response.status);
    return response.json();
}

async function send() {
    const seconds = Math.min(0.1, elapsed);
    const down = (key) => Number(held.has(key));
    const input = {
        forward: clamp(forward + down('KeyW') - down('KeyS'), -1, 1),
        right: clamp(right + down('KeyD') - down('KeyA'), -1, 1),
        turn: turn + (down('ArrowRight') - down('ArrowLeft')) * seconds * 2.38,
        tilt: tilt + (down('ArrowDown') - down('ArrowUp')) * seconds * 1.52,
        sprint: held.has('ShiftLeft') || held.has('ShiftRight') || Math.hypot(right, forward) > 0.91,
        jump,
        interact,
        home,
        restart,
        seconds,
    };
    if (
        !pendingScene &&
        !home &&
        !restart &&
        !jump &&
        !interact &&
        !input.turn &&
        !input.tilt &&
        !input.forward &&
        !input.right &&
        !player.airborne &&
        !player.speed &&
        (!regionWarning || performance.now() < retryAfter)
    ) {
        elapsed = 0;
        return;
    }
    const scene = pendingScene;
    busy = true;
    pendingScene = null;
    elapsed = turn = tilt = 0;
    jump = interact = home = restart = false;
    try {
        const data = await post('/input', { revision, regionVersion, scene, input });
        if (!ended && !lost) {
            accept(data);
            if (input.home || input.restart) pose = { ...player };
        }
    } catch (error) {
        if (!ended) stop('无法与本地游戏继续通信，请检查宿主并刷新页面。' + error.message);
        console.error(error);
    } finally {
        busy = false;
    }
}

function frame(ms) {
    if (ended) return;
    requestAnimationFrame(frame);
    const dt = clamp((ms - last) * 0.001, 0, 0.1);
    last = ms;
    if (lost || document.hidden || guide.open) return;
    elapsed = Math.min(0.1, elapsed + dt);
    if (!busy) send();
    const alpha = 1 - Math.exp(-dt * 26);
    for (const k of ['x', 'y', 'z', 'pitch']) pose[k] += (player[k] - pose[k]) * alpha;
    for (const k of ['heading', 'yaw']) {
        const diff = player[k] - pose[k];
        pose[k] += Math.atan2(Math.sin(diff), Math.cos(diff)) * alpha;
    }
    pose.airborne = player.airborne;
    pose.speed = player.speed;
    pose.mask = player.mask;
    pose.sealMask = player.sealMask;
    clock += dt * (reduced ? 0.26 : 1);
    updateSealPrompt(pose);
    graphics.draw(pose, clock, dt);
}

function showGuide() {
    clearInput();
    if (guide.open) guide.close();
    else guide.showModal();
}
window.addEventListener('blur', clearInput);
document.addEventListener('visibilitychange', clearInput);
window.addEventListener('keydown', (e) => {
    if (!player || ended || e.metaKey || e.ctrlKey || e.altKey) return;
    unlockSound();
    if (e.code === 'KeyH' && !e.repeat) {
        showGuide();
        return;
    }
    if (guide.open) return;
    if (e.code === 'Escape') {
        e.preventDefault();
        showGuide();
        return;
    }
    const index = Number(e.key) - 1;
    if (!e.repeat && scenes[index]) choose(scenes[index].dataset.scene);
    if (!controls.includes(e.code)) return;
    e.preventDefault();
    held.add(e.code);
    if (e.repeat) return;
    if (e.code === 'Space') jump = true;
    if (e.code === 'KeyE') interact = true;
    if (e.code === 'KeyR') {
        clearInput();
        home = true;
    }
});
window.addEventListener('keyup', (e) => held.delete(e.code));
document.addEventListener('pointerdown', unlockSound);
canvas.addEventListener('pointerdown', (e) => {
    if (drag || guide.open) return;
    canvas.setPointerCapture(e.pointerId);
    drag = { id: e.pointerId, x: e.clientX, y: e.clientY };
});
canvas.addEventListener('pointermove', (e) => {
    if (e.pointerId !== drag?.id) return;
    turn += (e.clientX - drag.x) * 0.006;
    tilt += (e.clientY - drag.y) * 0.004;
    drag.x = e.clientX;
    drag.y = e.clientY;
});
canvas.addEventListener('lostpointercapture', () => (drag = null));
const pad = $('pad');
function moveStick(e) {
    if (e.pointerId !== stick) return;
    const rect = pad.getBoundingClientRect();
    const x = e.clientX - rect.left - rect.width / 2,
        y = e.clientY - rect.top - rect.height / 2;
    const r = Math.max(36, Math.hypot(x, y));
    right = x / r;
    forward = -y / r;
    pad.firstElementChild.style.transform = 'translate(' + right * 31 + 'px,' + -forward * 31 + 'px)';
}
pad.addEventListener('pointerdown', (e) => {
    stick = e.pointerId;
    pad.setPointerCapture(e.pointerId);
    moveStick(e);
});
pad.addEventListener('pointermove', moveStick);
pad.addEventListener('lostpointercapture', () => {
    stick = null;
    right = forward = 0;
    pad.firstElementChild.style.transform = '';
});
$('jump').onpointerdown = () => (jump = true);
$('interact').onpointerdown = () => (interact = true);
for (const b of scenes) b.onclick = () => choose(b.dataset.scene);
$('help').onclick = $('resume').onclick = $('close').onclick = showGuide;
$('audio').onclick = () => {
    sound = !sound;
    $('audio').setAttribute('aria-pressed', String(sound));
    $('audio')
        .querySelector('use')
        .setAttribute('href', sound ? '#sound' : '#muted');
    if (sound) {
        unlockSound();
        effect(370, 601, 0.19, 0.055);
    }
};
$('home').onclick = () => {
    home = true;
    guide.close();
};
$('restart').onclick = () => {
    restart = true;
    guide.close();
};
$('quit').onclick = async () => {
    try {
        await post('/quit', {});
        stop('旅途结束，已退出游戏。可关闭此页面。');
    } catch {
        stop('与宿主的连接已断开。');
    }
};

canvas.addEventListener('webglcontextlost', (e) => {
    e.preventDefault();
    lost = true;
    clearInput();
    notify('图形上下文已丢失，正在恢复…', 10000);
});
canvas.addEventListener('webglcontextrestored', () => location.reload());
async function init() {
    try {
        graphics = renderer(canvas);
        const response = await fetch('/state');
        if (!response.ok) throw Error('读取场景失败 ' + response.status);
        accept(await response.json());
        graphics.draw(pose, 0, 0);
        $('status').hidden = true;
        $('hud').hidden = false;
        requestAnimationFrame(frame);
    } catch (error) {
        console.error(error);
        stop('载入失败。' + error.message);
    }
}
init();
