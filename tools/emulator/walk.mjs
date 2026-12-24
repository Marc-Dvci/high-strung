// Plays the installed game on the PICO emulator, from the first lamp to the last, by clicking what is on screen.
//
//   node tools/emulator/walk.mjs [--apk high-strung.apk] [--levels 24] [--with controller|eye_hand] [--shots folder]
//
// Needs a running emulator (pico-cli emulator start). ADB and PICO_CLI may name adb and pico-cli's index.js.
import { spawnSync } from 'node:child_process'
import { mkdirSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import path from 'node:path'

const option = (name, other) => { const i = process.argv.indexOf('--' + name); return i > 0 ? process.argv[i + 1] : other }
const APP = 'io.github.marcdvci.highstrung'
const levels = Number(option('levels', 24)), source = option('with', 'controller'), shots = option('shots')
const run = (file, args) => spawnSync(file, args, { encoding: 'utf8', maxBuffer: 1 << 28 })
const adb = (...args) => run(process.env.ADB ?? 'adb', args).stdout ?? ''
const pico = (...args) => (process.env.PICO_CLI ? run(process.execPath, [process.env.PICO_CLI, ...args]) : run('pico-cli', args)).stdout ?? ''
const sleep = ms => new Promise(done => setTimeout(done, ms))

let steps = 0, failed = 0
const check = (what, ok, more = '') => { steps++; if (!ok) failed++; console.log(`${ok ? 'ok  ' : 'FAIL'} ${what}${more ? '  ' + more : ''}`); return ok }

function journal() {
  const lines = adb('logcat', '-d', '-s', 'Unity:V').split('\n').filter(l => l.includes('[Journal] '))
  // The last line may be cut off while it is being written.
  for (const line of lines.reverse()) try { return JSON.parse(line.split('[Journal] ')[1]) } catch { }
  return { at: {}, answer: [], sign: '' }
}

/** Waits until what the game says satisfies a condition, and returns it. */
async function until(condition, seconds = 12) {
  let j
  for (const end = Date.now() + seconds * 1000; Date.now() < end; await sleep(150)) if (condition(j = journal())) return j
  return { ...j, late: true }
}

/** Waits until something hangs still, as a player does before cutting it. */
async function still(what) {
  // Compared over more than a second, twice: at the end of a swing everything stands still for a moment.
  let last, calm = 0
  for (const end = Date.now() + 25000; Date.now() < end && calm < 2; await sleep(1100)) {
    const now = journal().at[what]
    calm = now && last && Math.hypot(now[0] - last[0], now[1] - last[1]) < 0.002 ? calm + 1 : 0
    last = now
  }
}

/** Presses something until the game answers, three times at most, as a player would who saw that nothing happened. */
async function pressUntil(what, condition, hold = 120, seconds = 4) {
  let j = { late: true }
  for (let again = 0; again < 3 && j.late; again++) {
    press(journal(), what, hold)
    j = await until(condition, seconds)
  }
  return j
}

function press(j, what, hold = 120) {
  const [x, y] = j.at[what] ?? []
  if (x === undefined) return false
  pico('emulator', 'input', 'tap', '--source', source, ...(source === 'controller' ? ['--hand', 'right'] : []), '--x', `${x}`, '--y', `${y}`, '--hold-ms', `${hold}`, '--format', 'json')
  return true
}

/** Moves the player's head, as a step of the PICO CLI's camera plan. */
function turn(step) {
  const plan = path.join(tmpdir(), 'high-strung-turn.json')
  writeFileSync(plan, JSON.stringify({ version: 1, sourceText: 'turn', steps: [step] }))
  pico('capture', 'camera', 'move', '--ttl', '600', '--intent-json', '@' + plan)
}

function picture(name) {
  if (!shots) return
  mkdirSync(shots, { recursive: true })
  pico('capture', 'screenshot', '--replace', '--spatial', '--size', '1920x1080', '-o', path.resolve(shots, name + '.png'))
}

const settled = level => j => j.level === level && j.ready && j.answer.length > 0 && Object.keys(j.at).some(k => k.startsWith('link'))

if (option('apk')) check('the APK installs', adb('install', '-r', '-g', option('apk')).includes('Success'))
pico('emulator', 'input', 'mode', source === 'controller' ? 'controller_right' : source)
adb('shell', 'am', 'force-stop', APP)
adb('logcat', '-G', '16M') // the headset's own services say a lot
adb('logcat', '-c')
adb('shell', 'am', 'start', '-n', `${APP}/com.unity3d.player.UnityPlayerActivity`, '--ez', 'journal', 'true', '--ez', 'fresh', 'true')

let j = await until(settled(1), 30)
check('the first lamp hangs in the scanned room', !j.late && j.meshes > 0, `${j.meshes} surfaces`)

// A mistake on purpose: a loose cord changes nothing, and it can be tied back.
j = await pressUntil('link 3', j => j.level === 1 && j.cuts === 1 && 'Tie it back' in j.at, 900)
check('cutting a loose cord moves nothing, and the sign says so', !j.late && Math.abs(j.rise) < 0.012 && j.sign.includes('loose'))
j = await pressUntil('Tie it back', j => j.level === 1 && j.cuts === 0 && 'Hint' in j.at)
check('it can be tied back', !j.late)
j = await pressUntil('Hint', j => j.sign.includes('two springs') && 'Show me' in j.at)
check('the sign gives a hint', !j.late)

turn({ kind: 'in-place', horizontalDegrees: 100, verticalDegrees: 0, durationMs: 900 })
j = await until(j => 'Hang it here' in j.at)
check('turned away, a sign offers to hang the lamp there', !j.late)
picture('turned')
pico('capture', 'camera', 'reset')
j = await until(j => !('Hang it here' in j.at) && 'link 1' in j.at)
check('turned back, the sign goes', !j.late)

const speeds = []
for (let level = 1; level <= levels; level++) {
  j = await until(settled(level))
  if (level > 1) picture(`${String(level).padStart(2, '0')}-before`)
  if (!check(`level ${level} hangs`, !j.late && j.cuts === 0 && !j.solved)) break
  const answer = j.answer
  for (const [n, k] of answer.entries()) {
    await still(`link ${k}`)
    await pressUntil(`link ${k}`, j => j.level === level && j.cuts === n + 1, 900, 3)
  }
  j = await until(j => j.level === level && (j.solved || j.broken) && 'Levels' in j.at)
  speeds.push(j.fps)
  if (!check(`level ${level} is solved with ${answer.length} ${answer.length === 1 ? 'cut' : 'cuts'}`, !j.late && j.solved && j.cuts === answer.length,
    `the lamps went up ${Math.round(j.rise * 100)} cm, ${j.fps} frames a second`)) break
  if (level === 1) {
    check('the sign gives the same height', j.sign.includes(` ${Math.round(j.rise * 100)} cm`))
    await pressUntil('Levels', j => 'lamp 1' in j.at)
    j = await pressUntil('Close', j => j.ready && 'Next' in j.at)
    check('the way on is still there after a look at the lamps', !j.late && j.sign.includes('cm'))
  }
  picture(`${String(level).padStart(2, '0')}-solved`)
  if (level < Math.min(levels, 24)) await pressUntil('Next', j => j.level === level + 1)
}

j = await pressUntil('Levels', j => 'lamp 1' in j.at)
await sleep(1800)
check('the lamps come down to choose a level', !j.late && Object.keys(journal().at).filter(k => k.startsWith('lamp')).length === 24)
picture('levels')
j = await pressUntil('lamp 5', j => j.level === 5)
check('pointing at lamp 5 hangs level 5', !j.late)
await until(settled(5))
j = await pressUntil("Tonight's lamp", j => j.level === 0)
check("tonight's lamp hangs", !j.late)

console.log(`${steps - failed} of ${steps} steps passed, slowest ${Math.min(...speeds)} frames a second`)
process.exit(failed ? 1 : 0)
