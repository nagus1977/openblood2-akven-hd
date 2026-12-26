// Public metadata checks. No internet, executable or commercial files required.
import { readFileSync, statSync } from 'node:fs'
import { test } from 'node:test'
import assert from 'node:assert/strict'

const root = new URL('./', import.meta.url)
const read = file => readFileSync(new URL(file, root), 'utf8').replaceAll('\r\n', '\n')
const docs = ['README.md', 'README.de.md', 'VERIFICATION.md', 'docs/LEVELS.md', 'profiles/README.md']

test('links and images resolve inside the source package', () => {
  for (const file of docs) {
    const links = Array.from(read(file).matchAll(/\]\(([^)]+)\)/g), match => match[1])
    assert.ok(links.length >= 3, file)
    for (const link of links) {
      if (/^https:\/\//.test(link) || link.startsWith('#')) continue
      const target = new URL(link.split('#')[0], new URL(file, root))
      assert.ok(target.href.startsWith(root.href), link)
      assert.ok(statSync(target).isFile(), link)
    }
  }
})

test('setup guides link to the localized images and the same comparison pair', () => {
  const assets = {
    'windows-de': '30ae227b-1ca0-4ec3-a54e-0efe8df38726',
    'windows-en': 'f8e922a9-24d1-4da9-b3d1-4ac0e34da25d',
    'graphics-de': '08319313-a391-4cbe-8885-731e93f8fb38',
    'graphics-en': '12290d21-7512-4fdb-be14-12924f1631f5',
    'setup-de': '11d96eb1-4ff5-4e64-8e06-f4add3a56222',
    'setup-en': 'e2af5a3a-9dd6-4b0e-9b06-c68ffb92ac1a',
    'city-before': 'b29c7d9b-3e21-46b8-8445-480ceb2c20af',
    'city-after': '88a820c9-566c-42a3-8b8f-cedb45de8ad4'
  }
  assert.equal(new Set(Object.values(assets)).size, 8)
  for (const [file, language] of [['README.md', 'en'], ['README.de.md', 'de']]) {
    const text = read(file)
    const images = [...text.matchAll(/!\[[^\]]+\]\(([^)]+)\)/g)].map(m => m[1])
    const expected = ['setup-' + language, 'graphics-' + language, 'windows-' + language, 'city-before', 'city-after']
    assert.equal(images.length, expected.length, file)
    for (const name of expected) {
      const url = 'https://github.com/user-attachments/assets/' + assets[name]
      assert.ok(images.includes(url), name)
      if (name.startsWith('city-')) assert.ok(read('docs/LEVELS.md').includes(url), name)
    }
  }
})

test('the 2.0.0 reference list agrees with both converters', () => {
  const data = read('Archives.cs')
  const js = read('openblood2-hd.mjs')
  const report = read('VERIFICATION.md')
  const outputs = [...data.matchAll(/new Fingerprint\("(Akven-[^"]+\.REZ)",(\d+),"([0-9a-f]{64})",(\d+)\)/g)]
  assert.equal(outputs.length, 5)
  let shared = 0
  for (const [, name, size, hash] of outputs) {
    assert.ok(report.includes(name) && report.includes(hash), name)
    assert.ok(report.replaceAll(',', '').includes(size), name)
    if (js.includes(hash)) shared++
  }
  assert.equal(shared, 2)
  assert.ok(read('Launcher.cs').includes('AssemblyFileVersion("2.0.0.0")'))
  assert.ok(read('Windows.cs').includes('VersionText="2.0.0"'))
})

test('the recorded map checks cover both campaigns and 19 detail overrides', () => {
  const lines = read('docs/LEVELS.md').split('\n').filter(l => l.includes('.dat` |'))
  const rows = lines.map(l => l.split('|').slice(1,-1).map(s => s.trim().replaceAll('`', '')))
  assert.equal(rows.length, 41)
  assert.equal(new Set(rows.map(r => [r[1].includes('NM'), r[0]].join('/'))).size, 41)
  assert.equal(rows.filter(r => r[1].includes('NM')).length, 7)
  const detail = rows.filter(r => r[1].includes('Detail'))
  assert.equal(detail.length, 19)
  assert.equal(detail.reduce((n, r) => n + Number(r[4]) - Number(r[5]), 0), 180)
  assert.ok(rows.every(r => r[2] === 'OK' && r[3] === 'OK' && Number(r[6].replaceAll(',', '')) > 0))
})

test('the distribution includes only the expected control and graphics options', () => {
  const desktop = read('profiles/autoexec.cfg')
  const keys = read('profiles/controls.cfg')
  const preferences = read('profiles/preferences.cfg')
  const presets = read('Presets.cs')
  assert.equal(keys.trimEnd(), presets.match(/const string Modern=@"([\s\S]*?)";/)[1])
  assert.equal((desktop.match(/^rangebind /gm) ?? []).length, 46)
  assert.equal((desktop.match(/^AddAction /gm) ?? []).length, 55)
  const actions = new Set([...desktop.matchAll(/^AddAction (\w+) /gm)].map(x => x[1]))
  for (const line of desktop.split('\n').filter(l => l.startsWith('rangebind '))) {
    for (const binding of [...line.matchAll(/"([^"]+)"/g)].slice(2)) assert.ok(actions.has(binding[1]), line)
  }
  for (const fragment of ['"MouseInvertYAxis" "1.000000"', '"UseWheel" "1.000000"', '"InputRate" "16.000000"',
    '"Taste 0"', '"Taste 1"', '"Rad"', '"##29" 0.000000 0.000000 "Jump"', '"##46" 0.000000 0.000000 "Duck"'])
    assert.ok(desktop.includes(fragment), fragment)
  for (const line of ['version=14','resolution_width=2560','resolution_height=1440','antialiasing=3',
    'fps_limit=120','invert_y=1','mouse_look=1','run_lock=0','language=de','vsync=0','subtitles=1'])
    assert.ok(preferences.split('\n').includes(line), line)
  const cfg = read('profiles/dgVoodoo.conf')
  for (const key of ['Filtering = 16','OutputAPI = d3d12_fl11_0','FPSLimit = 60','Antialiasing = 8x'])
    assert.ok(cfg.includes(key), key)
  assert.equal(read('profiles/dgVoodoo-5K.conf'),
    cfg.replace('Resolution = unforced','Resolution = 2x').replace('Antialiasing = 8x','Antialiasing = off'))
  assert.doesNotMatch([desktop, keys, preferences, cfg].join('\n'), /CardDesc|NumRuns|[a-z]:[\\/]|^exec\b/mi)
})

test('all classic patches in the Windows guide match the code', () => {
  const doc = read('profiles/README.md')
  const code = [read('Classic.cs'), read('Windows.cs'), read('Archives.cs')].join('\n')
  const hashes = [...doc.matchAll(/[a-f0-9]{64}/g)]
  assert.ok(hashes.length >= 11)
  for (const [hash] of hashes) assert.ok(code.includes(hash), hash)
})
