// Music streams from the current module. Short cues are scheduled on the audio clock.
const themes = ['theme', 'meadow', 'harbor', 'zenith']
export class Sound {
  ctx = null
  settings = {}
  track = 'theme'
  playing = null
  cooldown = new Map()

  unlock() {
    if (!window.AudioContext) return
    if (!this.ctx) {
      const c = this.ctx = new AudioContext()
      this.fx = c.createGain()
      this.music = c.createGain()
      this.out = c.createDynamicsCompressor()
      this.out.threshold.value = -12
      this.out.ratio.value = 6
      this.out.connect(c.destination)
      this.fx.connect(this.out)
      this.music.connect(this.out)
      this.noise = c.createBuffer(1, c.sampleRate * .6, c.sampleRate)
      const data = this.noise.getChannelData(0)
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1
      this.configure(this.settings)
      this.tune(this.track)
    }
    if (this.ctx.state === 'suspended') this.ctx.resume().catch(() => {})
  }

  configure(settings) {
    this.settings = settings
    if (!this.ctx) return
    this.fx.gain.setTargetAtTime(settings.quiet ? 0 : settings.sfx / 100, this.ctx.currentTime, .018)
    this.music.gain.setTargetAtTime(settings.quiet ? 0 : settings.music / 100, this.ctx.currentTime, .035)
  }

  tune(name) {
    this.track = name || 'theme'
    const c = this.ctx
    if (!c || this.playing?.name === this.track || !themes.includes(this.track)) return
    const previous = this.playing
    if (previous) {
      previous.level.gain.setTargetAtTime(0, c.currentTime, .1)
      setTimeout(() => {
        previous.audio.pause()
        previous.audio.removeAttribute('src')
        previous.audio.load()
        previous.level.disconnect()
        previous.source.disconnect()
      }, 570)
    }
    const audio = new Audio('/media/' + this.track + '.mp3')
    audio.loop = true
    const source = c.createMediaElementSource(audio), level = c.createGain()
    level.gain.value = 0
    level.gain.setTargetAtTime(1, c.currentTime, .2)
    source.connect(level).connect(this.music)
    this.playing = { audio, level, source, name: this.track }
    audio.play().catch(() => {})
  }

  stop() {
    this.playing?.audio.pause()
    this.ctx?.close()
    this.ctx = this.playing = null
  }

  visibility(hidden) {
    if (!this.ctx) return
    if (hidden) {
      this.playing?.audio.pause()
      this.ctx.suspend().catch(() => {})
    } else {
      this.unlock()
      this.playing?.audio.play().catch(() => {})
    }
  }

  cue(kind, pan = 0) {
    if (!this.ctx || this.settings.quiet || !this.settings.sfx) return
    const c = this.ctx, now = c.currentTime
    if (now < (this.cooldown.get(kind) || 0)) return
    this.cooldown.set(kind, now + (kind === 'shot' ? .08 : .055))
    const tone = (from, to, length, volume, type = 'sine', wait = 0) => {
      const time = now + wait
      const gain = c.createGain(), stereo = c.createStereoPanner()
      stereo.pan.value = Math.max(-.9, Math.min(.9, pan))
      gain.gain.setValueAtTime(.0001, time)
      gain.gain.exponentialRampToValueAtTime(volume, time + .009)
      gain.gain.exponentialRampToValueAtTime(.0001, time + length)
      gain.connect(stereo).connect(this.fx)
      let source
      if (type === 'wind') {
        source = c.createBufferSource()
        source.buffer = this.noise
        const filter = c.createBiquadFilter()
        filter.type = 'bandpass'
        filter.frequency.setValueAtTime(from, time)
        filter.frequency.exponentialRampToValueAtTime(to, time + length)
        source.connect(filter).connect(gain)
      } else {
        source = c.createOscillator()
        source.type = type
        source.frequency.setValueAtTime(from, time)
        source.frequency.exponentialRampToValueAtTime(to, time + length)
        source.connect(gain)
      }
      source.start(time)
      source.stop(time + length + .01)
      source.onended = () => { source.disconnect(); gain.disconnect(); stereo.disconnect() }
    }
    const chord = (...freq) => freq.forEach((f, i) => tone(f, f * 1.002, .54, .14, 'sine', .092 * i))
    switch (kind) {
      case 'shot': tone(630 + Math.random() * 35, 151, .16, .052, 'triangle'); break
      case 'enemy': tone(220, 71, .28, .104, 'triangle'); break
      case 'dash': tone(620, 3000, .36, .35, 'wind'); break
      case 'nova': tone(2000, 180, .55, .46, 'wind'); tone(168, 42, .53, .24); chord(350, 700); break
      case 'hurt': tone(196, 63, .32, .22, 'triangle'); tone(850, 400, .22, .28, 'wind'); break
      case 'hit': tone(1140, 480, .067, .056); break
      case 'crit': tone(1540, 415, .18, .076, 'triangle'); break
      case 'kill': tone(318, 69, .23, .17); tone(2800, 340, .24, .15, 'wind'); break
      case 'alarm': tone(343, 590, .35, .076, 'triangle'); break
      case 'storm': case 'rage': tone(145, 26, .5, .26); tone(650, 99, .54, .54, 'wind'); break
      case 'coin': tone(1090, 1350, .19, .068); break
      case 'heal': case 'buy': case 'upgrade': chord(523, 784, 1046); break
      case 'level': case 'node': chord(440, 554, 660, 880); break
      case 'market': case 'start': case 'gate': chord(392, 587, 740); break
      case 'lost': chord(392, 311, 220, 196); break
      case 'won': chord(294, 440, 587, 740, 880, 1175); break
      case 'click': tone(502, 764, .14, .093); break
    }
  }
}
