export class Input {
  held = new Set()
  taps = {}
  buttons = []
  pointer = null
  stick = null
  pad = [0, 0, 0, 0]

  constructor(active, command, unlock) {
    this.active = active
    this.command = command
    const knob = document.querySelector('#stick')
    this.knob = knob
    const keys = { Space: 'dash', KeyE: 'nova', KeyQ: 'heal' }
    window.addEventListener('keydown', e => {
      if (e.altKey || e.metaKey || e.ctrlKey || e.isComposing) return
      unlock()
      if (e.code === 'Escape') {
        if (!e.repeat) command('back')
        return
      }
      if (e.code === 'F3') {
        e.preventDefault()
        if (!e.repeat) command('debug')
        return
      }
      if (!active()) {
        if (!e.repeat && /^Digit[123]$/.test(e.code)) this.choices()[Number(e.key) - 1]?.click()
        if (e.code === 'Enter' && !e.repeat && document.activeElement === document.body) {
          e.preventDefault()
          this.choices()[0]?.click()
        }
        return
      }
      if (['ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Space','Tab'].includes(e.code)) e.preventDefault()
      if (e.repeat) return
      if (e.code === 'KeyH' || e.code === 'Tab') command('book')
      else if (e.code === 'KeyI') command('bag')
      else if (keys[e.code]) this.taps[keys[e.code]] = true
      else this.held.add(e.code)
    })
    window.addEventListener('keyup', e => this.held.delete(e.code))
    window.addEventListener('blur', () => { if (active()) command('pause'); this.reset() })
    window.addEventListener('contextmenu', e => e.preventDefault())
    window.addEventListener('pointerdown', e => {
      unlock()
      if (e.pointerType === 'touch') document.body.classList.add('touch')
      if (!active()) return
      const skill = e.target.closest('[data-skill]')
      if (skill) { this.taps[skill.dataset.skill] = true; return }
      if (e.target.closest('button, input, select')) return
      if (e.pointerType === 'touch' && e.clientX < innerWidth * .56) {
        this.stick = { id: e.pointerId, x: e.clientX, y: e.clientY, dx: 0, dy: 0 }
        knob.style.left = e.clientX + 'px'
        knob.style.top = e.clientY + 'px'
        knob.classList.add('held')
      } else if (e.button === 2) this.taps.dash = true
      else this.pointer = { id: e.pointerId, x: e.clientX, y: e.clientY }
    }, true)
    window.addEventListener('pointermove', e => {
      if (this.stick?.id === e.pointerId) {
        const s = this.stick, x = e.clientX - s.x, y = e.clientY - s.y, size = Math.max(39, Math.hypot(x, y))
        s.dx = x / size
        s.dy = y / size
        knob.firstElementChild.style.transform = `translate(${s.dx * 34}px,${s.dy * 34}px)`
      } else if (this.pointer?.id === e.pointerId) {
        this.pointer.x = e.clientX
        this.pointer.y = e.clientY
      }
    })
    for (const type of ['pointerup', 'pointercancel']) window.addEventListener(type, e => {
      if (this.pointer?.id === e.pointerId) this.pointer = null
      if (this.stick?.id === e.pointerId) this.clearStick()
    })
  }

  choices() {
    return [...document.querySelectorAll('#ui [data-choice]:enabled')]
  }

  clearStick() {
    this.stick = null
    this.knob.classList.remove('held')
    this.knob.removeAttribute('style')
    this.knob.firstElementChild.removeAttribute('style')
  }

  reset() {
    this.held.clear()
    this.taps = {}
    this.pointer = null
    this.clearStick()
  }

  gamepad() {
    const g = navigator.getGamepads?.()[0]
    if (!g || g.mapping !== 'standard') {
      if (this.buttons.length) { this.buttons = []; this.pad.fill(0) }
      return
    }
    const buttons = g.buttons.map(b => b.pressed)
    const pressed = i => buttons[i] && !this.buttons[i]
    this.pad = g.axes.slice(0, 4).map(v => Math.abs(v) > .19 ? v : 0)
    if (pressed(9) || pressed(1)) this.command('back')
    else if (this.active()) {
      if (pressed(0)) this.taps.dash = true
      if (pressed(2)) this.taps.nova = true
      if (pressed(3)) this.taps.heal = true
    } else {
      const list = [...document.querySelectorAll('#ui button:enabled,#ui summary')]
      const i = list.indexOf(document.activeElement)
      let d = pressed(12) || pressed(14) ? -1 : pressed(13) || pressed(15) ? 1 : 0
      if (d) list[(i + d + list.length) % list.length]?.focus()
      if (pressed(0)) (list[i] || this.choices()[0] || list[0])?.click()
    }
    this.buttons = buttons
  }

  read(player) {
    const key = (a,b) => Number(this.held.has(a) || this.held.has(b))
    let [x,y,aimX,aimY] = this.pad
    x += key('KeyD','ArrowRight') - key('KeyA','ArrowLeft') + (this.stick?.dx || 0)
    y += key('KeyS','ArrowDown') - key('KeyW','ArrowUp') + (this.stick?.dy || 0)
    if (this.pointer) {
      aimX = this.pointer.x - player.x
      aimY = this.pointer.y - player.y
    }
    const result = { x,y,aimX,aimY,...this.taps }
    this.taps = {}
    return result
  }
}
