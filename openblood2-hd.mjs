#!/usr/bin/env node
// OpenBlood2 HD converter, 1.0.0. Unofficial, offline, single-player only.
// Uses Node's standard library. Reads the user's game and mod archives.
// Writes new data-only REZ files. No downloads, game launch or in-place edits.

import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';

const VERSION = '1.0.0';
const MiB = 1024 * 1024;
const HEADER = 168;
const INPUTS = new Map([
  ['BLOOD2.REZ',   [267758913, '774f87fe0dc17ab51a5e0f0b2e520ecbac0b834d2dd2d4a7081f0bebf02f944c']],
  ['BLOOD2P.REZ',  [ 24133434, '4bc1449e0de606cc719e4f8354f0bd6c27ade84fd16f8c9892956d24fa32c53b']],
  ['BLOOD2P2.REZ', [  2337176, '16e75c9e096c17c5df8518cc5f7297cb494a1e6258ae22cba8c79a8aa69c19ba']],
  ['BLOOD2NM.REZ', [108939094, '1cea55af99bac88fed18bbcad0e10d01f0b420443980033c7cb899ef9b7429f8']],
  ['HD-TEX.REZ',   [820120027, '905b5dc28aba0f1f0da95e62796363e3235abee7ac160775daea519b3d7dedf4']],
  ['HD-SKINS.REZ', [529187760, '26bc4c864c7f3718bbc3276422c5e64be3de92ffac5ec7d8915b017e44deb307']]
]);

const RETAIL = 'Akven-OB2.REZ';
const ADDON = 'Akven-NM.REZ';
const OUTPUTS = new Map([
  [RETAIL, [1012252269, '84beeef14d298143275fcff24685f862bc47dcc68a5a8df0218efdfb3f86014a', 3437]],
  [ADDON,  [ 118456529, '7e880c221337c381d1ad8658c671ba3103dcea904ce6211054e45e5351d04c79', 449]]
]);

const HELP = [
  'OpenBlood2 HD converter ' + VERSION + ' | Akven v1.4 | OpenBlood2 v0.7.0',
  '',
  'node openblood2-hd.mjs --game DIR [--pack DIR] [--out DIR] [--retail-only] [--check]',
  'node openblood2-hd.mjs --verify DIR [--retail-only]',
  '',
  '--game DIR     Blood II retail 2.1 directory with the original REZ files',
  '--pack DIR     Directory containing HD-TEX.REZ and HD-SKINS.REZ (default GAME/Custom)',
  '--out DIR      New or empty output directory (default ./OpenBlood2-HD)',
  '--retail-only  Ignore the expansion even if BLOOD2NM.REZ is present',
  '--check        Check inputs and plan all maps without writing any files',
  '--verify DIR   Check existing outputs against the known reference hashes',
  '--help         Print these instructions',
  '--version      Print the converter version',
  '',
  'Use your own original files. No menu pack or additional packages are needed.',
  'Only the reference data hashes in INPUTS have been tested. Keep outputs private.'
].join('\n');

function check(ok, why) {
  if (!ok) throw new Error(why);
}

function options(argv) {
  const values = new Map();
  for (let i = 0; i < argv.length; i++) {
    const arg = argv[i];
    check(!values.has(arg), 'Repeated option ' + arg);
    if (['--game', '--pack', '--out', '--verify'].includes(arg)) {
      const value = argv[++i];
      check(value?.trim() && !value.startsWith('--'), 'Expected a directory after ' + arg);
      values.set(arg, path.resolve(value));
    } else {
      check(['--check', '--retail-only'].includes(arg), 'Unknown option ' + arg);
      values.set(arg, true);
    }
  }
  const game = values.get('--game');
  const retailOnly = values.has('--retail-only');
  // Select a fixed operation from the validated switches. A path is never a mode flag.
  if (values.has('--verify')) {
    check(values.size === 1 + Number(retailOnly), '--verify takes only a directory and optional --retail-only');
    return { mode: 'verify', directory: values.get('--verify'), retailOnly };
  }
  check(game, 'Please specify --game DIR. Use --help for examples.');
  return {
    mode: values.has('--check') ? 'check' : 'convert', game, retailOnly,
    pack: values.get('--pack') ?? path.join(game, 'Custom'),
    out: values.get('--out') ?? path.resolve('OpenBlood2-HD')
  };
}

// Files on case-sensitive systems may have a different extension case.
function findFile(folder, name) {
  const hits = fs.readdirSync(folder).filter(s => s.toUpperCase() === name.toUpperCase());
  check(hits.length, 'Missing ' + name + ' in ' + folder);
  check(hits.length === 1, 'Ambiguous filename ' + name + ' in ' + folder);
  const filename = path.join(folder, hits[0]);
  check(fs.lstatSync(filename).isFile(), name + ' must be a regular file, not a link');
  return filename;
}

function readAt(fd, pos, size) {
  check(Number.isSafeInteger(pos) && pos >= 0 && Number.isSafeInteger(size) &&
    size >= 0 && size <= 128 * MiB, 'Invalid read range');
  const bytes = Buffer.alloc(size);
  let done = 0;
  while (done < size) {
    const n = fs.readSync(fd, bytes, done, size - done, pos + done);
    check(n > 0, 'Unexpected end of file');
    done += n;
  }
  return bytes;
}

function verifyBytes(fd, name, [size, reference]) {
  const stat = fs.fstatSync(fd);
  check(stat.isFile() && stat.size === size, name + ' has an unexpected size. Expected ' +
    size + ' bytes, got ' + stat.size + '. Check the edition and extraction.');
  const digest = createHash('sha256');
  const buffer = Buffer.alloc(MiB);
  let pos = 0;
  while (pos < size) {
    const n = fs.readSync(fd, buffer, 0, Math.min(size - pos, buffer.length), pos);
    check(n > 0, 'Unexpected end of ' + name);
    digest.update(buffer.subarray(0, n));
    pos += n;
  }
  const sha = digest.digest('hex');
  check(sha === reference, name + ' SHA-256 mismatch.\n  Expected ' + reference +
    '\n  Received ' + sha + '\nOnly the tested data version is supported.');
  console.log('OK  ' + name + '  ' + sha);
}

function verifyOutputs(folder, retailOnly) {
  for (const [name, reference] of OUTPUTS) {
    if (retailOnly && name === ADDON) continue;
    const fd = fs.openSync(findFile(folder, name), 'r');
    try {
      verifyBytes(fd, name, reference);
      const { files, duplicates } = indexRez(fd);
      check(files.size === reference[2] && !duplicates.length, 'Invalid output directory in ' + name);
    } finally {
      fs.closeSync(fd);
    }
  }
}

// REZ v1. Index only. Resource paths never become OS paths.
function normalize(s) {
  return s.replaceAll('\\', '/').replace(/[A-Z]/g, c => c.toLowerCase());
}

function indexRez(fd) {
  const size = fs.fstatSync(fd).size;
  const header = readAt(fd, 0, HEADER);
  check(header.readUInt32LE(127) === 1, 'Expected REZ v1');
  const files = new Map(), duplicates = [], visited = new Set();

  function directory(at, len, prefix = '', depth = 0) {
    if (!len) return;
    check(at >= HEADER && at + len <= size && len <= 10 * MiB &&
      depth < 64 && prefix.length < 1024 && !visited.has(at), 'Invalid REZ directory');
    visited.add(at);
    const b = readAt(fd, at, len);
    let p = 0;
    function word() {
      const x = b.readUInt32LE(p);
      p += 4;
      return x;
    }
    function string() {
      const q = b.indexOf(0, p);
      check(q >= p && q - p < 4096, 'Invalid REZ name');
      const s = b.toString('latin1', p, q);
      p = q + 1;
      return s;
    }
    while (p < len) {
      const sub = word(), pos = word(), n = word();
      word(); // timestamp
      check(sub <= 1 && pos + n <= size && (!n || pos >= HEADER), 'Bad REZ entry');
      if (sub) {
        directory(pos, n, prefix + string() + '/', depth + 1);
        continue;
      }
      word(); // resource ID
      const ext = b.toString('latin1', p, p + 4).replaceAll('\0', '').split('').reverse().join('');
      p += 4;
      const keys = word(), name = string();
      string(); // description
      check(keys < 4096, 'Too many REZ keys');
      p += 4 * keys;
      const key = normalize(prefix + name + (ext ? '.' + ext : ''));
      const read = (max = n) => readAt(fd, pos, Math.min(n, max));
      // First occurrence wins inside one file. Later game patches still override it.
      if (files.has(key)) duplicates.push(key);
      else files.set(key, { key, ext, size: n, pos, read });
      check(files.size <= 100000, 'Too many REZ entries');
    }
    check(p === len, 'Invalid REZ directory length');
  }
  directory(header.readUInt32LE(131), header.readUInt32LE(135));
  return { files, duplicates };
}

function requiredInputs(opt) {
  // Only the expansion may be absent. Once selected, every input is mandatory.
  const addon = 'BLOOD2NM.REZ';
  const includeAddon = !opt.retailOnly && fs.readdirSync(opt.game).some(file => file.toUpperCase() === addon);
  return [...INPUTS].filter(([name]) => name !== addon || includeAddon);
}

function withInputs(opt, run) {
  const open = [], archives = new Map(), duplicates = [];
  try {
    for (const [name, expected] of requiredInputs(opt)) {
      const folder = name.startsWith('HD-') ? opt.pack : opt.game;
      const fd = fs.openSync(findFile(folder, name), 'r');
      open.push(fd);
      // Verify before parsing, on the same descriptor used for conversion.
      verifyBytes(fd, name, expected);
      const archive = indexRez(fd);
      archives.set(name, archive.files);
      duplicates.push(...archive.duplicates);
    }
    const known = ['textures/reds/mural4b.dtx', 'textures/reds/mural4.dtx',
      'skins_ao/worldobjects_ao/picture08.dtx'];
    check(duplicates.length === 3 && known.every(k => duplicates.includes(k)), 'Unexpected duplicate set');
    const base = new Map();
    for (const [name, entries] of archives) {
      if (!name.startsWith('HD-')) for (const [key, file] of entries) base.set(key, file);
    }
    const expansion = archives.has('BLOOD2NM.REZ');
    console.log(expansion ? 'Building retail and Nightmares' : 'Building retail only');
    run({ base, expansion, tex: archives.get('HD-TEX.REZ'), skins: archives.get('HD-SKINS.REZ') });
  } finally {
    for (const fd of open) fs.closeSync(fd);
  }
}

// DTX version -2. Indices for all levels precede all 4-bit alpha planes.
function imageInfo(entry) {
  const b = Buffer.isBuffer(entry) ? entry : entry.read(44);
  const bytes = Buffer.isBuffer(entry) ? entry.length : entry.size;
  check(b.length >= 44, 'DTX header too short');
  const w = b.readUInt16LE(8), h = b.readUInt16LE(10), mips = b.readUInt16LE(12);
  const flags = b.readUInt32LE(16);
  if (b.readUInt32LE(0) || b.readInt32LE(4) !== -2) return { other: true, w, h };
  check(w && h && !(w & (w - 1)) && !(h & (h - 1)) && w <= 1024 && h <= 1024 &&
    mips >= 1 && mips <= 8 && mips <= 1 + Math.log2(Math.max(w, h)) &&
    !b.readUInt16LE(14) && !(flags & ~43) && bytes <= 3 * MiB, 'Unsupported DTX layout');
  let indices = 0, alpha = 0, x = w, y = h;
  const levels = [];
  for (let i = 0; i < mips; i++) {
    levels.push({ x, y, indices, alpha });
    indices += x * y;
    alpha += Math.ceil(x * y / 2);
    x = Math.max(1, x >> 1);
    y = Math.max(1, y >> 1);
  }
  const expected = 1068 + indices + ((flags & 2) ? alpha : 0);
  return { w, h, mips, flags, indices, alpha, levels, bytes, delta: bytes - expected };
}

function checkImage(bytes) {
  const img = imageInfo(bytes);
  check(img.delta === 0, 'Invalid output DTX');
  return img;
}

function readSprite(buffer) {
  const count = buffer.readUInt32LE(0);
  check(count > 0 && count <= 4096, 'Invalid SPR frame count');
  const refs = [];
  let pos = 20;
  for (let i = 0; i < count; i++) {
    const n = buffer.readUInt16LE(pos);
    pos += 2;
    const name = normalize(buffer.toString('latin1', pos, pos + n));
    check(!name.includes('\0') && name.endsWith('.dtx'), 'Invalid SPR reference');
    refs.push(name);
    pos += n;
  }
  check(pos === buffer.length, 'Incorrect SPR length');
  return refs;
}

// Only change the first letter of an existing path, preserving its byte length.
function redirectSprite(bytes, mapFrame) {
  const frames = readSprite(bytes);
  let p = 20;
  for (const name of frames) {
    const len = bytes.readUInt16LE(p);
    p += 2;
    const target = mapFrame(name);
    check(name.slice(1) === target.slice(1), 'Invalid frame alias ' + name);
    if (name !== target) bytes[p] = target.charCodeAt(0);
    p += len;
  }
  const result = readSprite(bytes);
  check(result.every((n, i) => n === mapFrame(frames[i])), 'Sprite verification failed');
  return result;
}

// DAT v56 BSP reader. Retain all unparsed bytes from the original game.
// The first word of each model is the absolute offset just past that model.
function geometry(bytes, label) {
  let p = 0;
  const models = [], surfaces = [];
  function requireAt(ok, what) {
    check(ok, label + ' at byte ' + p + ' (' + what + ')');
  }
  function skip(n) {
    p += n;
    requireAt(n >= 0 && p <= bytes.length, 'range');
  }
  function u8() { return bytes.readUInt8(p++); }
  function u16() { const n = bytes.readUInt16LE(p); p += 2; return n; }
  function u32() { const n = bytes.readUInt32LE(p); p += 4; return n; }
  function string() {
    const len = u16(), pos = p;
    skip(len);
    return bytes.toString('latin1', pos, p);
  }
  function vector() {
    const v = [0, 4, 8].map(i => bytes.readFloatLE(p + i));
    skip(12);
    requireAt(v.every(Number.isFinite), 'vector');
    return v;
  }
  requireAt(u32() === 56, 'DAT version');
  const objects = u32(), start = u32();
  requireAt(objects >= 16 && objects < start && start <= bytes.length - 28, 'offsets');
  p = start;
  function model() {
    const begin = p, end = u32();
    requireAt(end > p + 36 && end <= bytes.length, 'model offset');
    skip(36);
    string(); // name
    skip(4);
    const [, planes, count, , polygons, leaves] = Array.from({ length: 10 }, u32);
    requireAt(count <= 2000000 && leaves <= 65536 && polygons <= 65536, 'model limits');
    skip(40);
    const span = u32(), names = u32(), textEnd = p + span;
    requireAt(names <= span && names <= 65536 && textEnd < end, 'texture table');
    const textures = [], offsets = [];
    for (let i = 0; i < names; i++) {
      const q = bytes.indexOf(0, p);
      requireAt(q >= p && q < textEnd, 'texture name');
      offsets.push(p);
      textures.push(normalize(bytes.toString('latin1', p, q)));
      p = q + 1;
    }
    requireAt(p === textEnd, 'end of names');
    const lengths = [];
    for (let i = 0; i < polygons; i++) {
      const len = u8() + u8();
      requireAt(len >= 3, 'polygon size');
      lengths.push(len);
    }
    for (let i = 0; i < leaves; i++) {
      const links = u16();
      if (links === 65535) skip(2);
      else for (let j = 0; j < links; j++) {
        skip(2);
        skip(u16());
      }
      skip(u16() * 4 + 4);
    }
    skip(planes * 16);
    const local = [];
    for (let i = 0; i < count; i++) {
      const off = p;
      skip(12);
      const u = vector(), v = vector();
      skip(36);
      const t = u16(), plane = u32(), flags = u32();
      skip(4);
      const effect = u8();
      requireAt(t < names && plane < planes && effect <= 1, 'surface');
      const fx = effect ? string() : '';
      const paramPos = p;
      const param = effect ? string() : '';
      skip(2);
      const item = { off, end: p, tex: textures[t], nameOff: offsets[t],
        u, v, flags, fx, paramPos, param, faces: 0 };
      local.push(item);
      surfaces.push(item);
    }
    for (const len of lengths) {
      skip(12);
      const idx = u32();
      requireAt(idx < local.length, 'face');
      local[idx].faces++;
      skip(len * 5);
    }
    requireAt(p <= end, 'end of model');
    models.push({ begin, end });
    p = end;
  }
  model();
  const count = u32();
  requireAt(count <= 4096, 'model count');
  for (let i = 0; i < count; i++) model();
  requireAt(p + 24 === bytes.length, 'footer');
  return { models, surfaces };
}

// In this particular map three destructible objects request environment
// mapping. Version 0.7.0 rejects the entire level when it sees this flag.
function fixChrome(bytes) {
  let p = bytes.readUInt32LE(4), changed = 0;
  const count = bytes.readUInt32LE(p);
  p += 4;
  const marker = Buffer.from('06004368726f6d650500000000010001', 'hex');
  for (let i = 0; i < count; i++) {
    const len = bytes.readUInt16LE(p);
    const obj = bytes.subarray(p + 2, p + 2 + len);
    p += len + 2;
    if (![80, 81, 744].includes(i)) continue;
    const name = obj.toString('ascii', 2, 2 + obj.readUInt16LE(0));
    const at = obj.indexOf(marker);
    check(name === 'CDestructableModel' && at >= 0 && obj.lastIndexOf(marker) === at,
      'Unexpected Chrome property in Spooky Mansion');
    obj[at + marker.length - 1] = 0;
    changed++;
  }
  check(changed === 3 && p === bytes.readUInt32LE(8), 'Unexpected object layout');
}

// Changes in Pan parameter lengths shift subsequent model offsets.
function applyEdits(bytes, models, edits) {
  let last = 0, delta = 0, i = 0;
  const parts = [];
  for (const model of models) {
    while (i < edits.length && edits[i].start < model.end) {
      const e = edits[i++];
      check(e.start >= model.begin + 4 && e.end <= model.end && e.start >= last,
        'Out-of-order or overlapping DAT edit');
      parts.push(bytes.subarray(last, e.start), e.data);
      last = e.end;
      delta += e.data.length - (e.end - e.start);
    }
    bytes.writeUInt32LE(model.end + delta, model.begin);
  }
  check(i === edits.length, 'Unapplied DAT edits');
  parts.push(bytes.subarray(last));
  return Buffer.concat(parts);
}

function scalePan(surface, scale) {
  const tokens = surface.param.trim().split(/\s+/);
  const valid = t => /^(up|down|left|right)$/i.test(t) || Number.isFinite(Number(t));
  check(tokens.length <= 2 && tokens.every(valid), 'Unsupported Pan syntax');
  const text = tokens.map(t => Number.isFinite(Number(t)) ? String(Number(t) / scale) : t)
    .join(' ').padEnd(surface.param.length, ' ');
  const data = Buffer.alloc(2 + text.length);
  data.writeUInt16LE(text.length, 0);
  data.write(text, 2, 'latin1');
  return { start: surface.paramPos, end: surface.end - 2, data };
}

function panVelocity(surface) {
  const [a, b] = surface.param.trim().split(/\s+/).map(Number);
  return surface.u.map((u, j) => u * (a || 0) + surface.v[j] * (b || 0));
}

// World textures share OpenBlood2's budgets with lightmaps, models,
// sprites and generated normal maps. These MiB targets are per-map
// estimates for color surfaces on the tested High renderer preset.
const TARGETS = {
  'worlds_ao/gabby_cc_g': 55,
  'worlds_ao/ishmael_cc_i': 58,
  'worlds_ao/ophelia_cc_o': 47,
  'worlds/02_cityhub': 58,
  'worlds/02_cityhubb': 56,
  'worlds/02_cityhubc': 58,
  'worlds/03_museum': 59,
  'worlds/09_abandoned_buildings': 50,
  'worlds/11_slaughter_house': 53,
  'worlds/12_train_station': 51.1,
  'worlds/12_train_stationb': 69,
  'worlds/13_downtown': 64,
  'worlds/16_bridge': 61,
  'worlds/17_entrance': 80,
  'worlds/19_lobby': 70,
  'worlds/21_laboratory': 66,
  'worlds/22_office': 64
};

// Keep equal-score ordering stable across operating systems and locales.
function compareKey(a, b) {
  const alphabet = '_./0123456789abcdefghijklmnopqrstuvwxyz';
  for (let i = 0; i < Math.min(a.length, b.length); i++) {
    if (a[i] !== b[i]) return alphabet.indexOf(a[i]) - alphabet.indexOf(b[i]);
  }
  return a.length - b.length;
}

function original(key) {
  if (key.startsWith('1prite')) return 's' + key.slice(1);
  if (key.startsWith('1exture')) return 't' + key.slice(1);
  return key;
}

function addonResource(key) {
  return /^(skins_ao|textures_ao|2extures_ao|worlds_ao)\//.test(key);
}

function plan({ base, expansion, tex, skins }) {
  const output = new Map(), textures = new Map(), sprites = new Map(), stock = new Map();
  let corrected = 0, masks = 0, spriteFixes = 0, maps = 0, adjusted = 0, padded = 0;

  function add(key, read) {
    check(!output.has(key), 'Duplicate output name ' + key);
    output.set(key, { key, read });
  }

  // The two DTX repairs only apply to the pinned v1.4 payloads.
  // Lower resolutions are existing mip levels, with no image resampling.
  function texture(entry, drop) {
    const d = imageInfo(entry);
    check(!d.other, 'Unknown DTX version in ' + entry.key);
    let count = d.mips, fill = false;
    if (d.delta !== 0) {
      if (count === 1 && !(d.flags & 2) && d.bytes === 1068 + d.indices * 85 / 64) {
        count = 4;
        corrected++;
      } else if ((d.flags & 2) && d.delta === -d.alpha) {
        const old = base.get(original(entry.key)).read();
        const info = checkImage(old);
        const palette = entry.read(1068).subarray(44);
        check((info.flags & 2) && old.subarray(1068 + info.indices).every(x => x === 255) &&
          palette.every((x, i) => i % 4 !== 0 || x === 255), 'Non-opaque alpha in ' + entry.key);
        fill = true;
        masks++;
      } else throw new Error('Unrecognized DTX payload ' + entry.key);
    }
    check(drop >= 0 && drop < count, 'Missing mip in ' + entry.key);

    function read() {
      let src = entry.read();
      if (count !== d.mips) src.writeUInt16LE(count, 12);
      if (fill) src = Buffer.concat([src, Buffer.alloc(d.alpha, 255)]);
      if (!drop) return src;
      const full = checkImage(src), level = full.levels[drop];
      const header = src.subarray(0, 1068);
      header.writeUInt16LE(level.x, 8);
      header.writeUInt16LE(level.y, 10);
      header.writeUInt16LE(count - drop, 12);
      const parts = [header, src.subarray(1068 + level.indices, 1068 + full.indices)];
      if (full.flags & 2) parts.push(src.subarray(1068 + full.indices + level.alpha));
      return Buffer.concat(parts);
    }
    return { w: d.w >> drop, h: d.h >> drop, flags: d.flags, read };
  }

  for (const [key, entry] of [...tex, ...skins]) {
    if (entry.ext !== 'DTX') continue;
    if (!expansion && key.startsWith('skins_ao/')) continue;
    let drop = 0;
    if (skins.has(key)) {
      let cap = /_pv_t\.dtx$/.test(key) ? 1024 : 512;
      if (/\/gibs\/|\/(powerups|worldobjects|ammo|casings)/.test(key)) cap = 256;
      const d = imageInfo(entry);
      while ((Math.max(d.w, d.h) >> drop) > cap) drop++;
    }
    const t = texture(entry, drop);
    textures.set(key, t);
    add(key, t.read);
  }
  check(corrected === 35 && masks === (expansion ? 23 : 0), 'Unexpected DTX repair count');

  // Use the stock frame records and the mod's same-length aliases.
  // This repairs the shortened first frame path in twins.spr.
  for (const [key, entry] of tex) {
    if (entry.ext !== 'SPR') continue;
    const source = base.get(original(key)).read(), mod = entry.read();
    check(source.subarray(0, 20).equals(mod.subarray(0, 20)), 'Sprite header mismatch ' + key);
    const frames = redirectSprite(source, name => '1' + name.slice(1));
    check(frames.every(n => textures.has(n)), 'Missing sprite texture ' + key);
    if (!source.equals(mod)) {
      check(key === 'sprites/twins.spr', 'Unexpected sprite edit ' + key);
      spriteFixes++;
    }
    sprites.set(key, frames);
    add(key, () => source);
  }
  check(spriteFixes === 1, 'Expected one sprite repair');

  function getStock(key) {
    if (!stock.has(key) && base.has(key)) stock.set(key, imageInfo(base.get(key)));
    return stock.get(key);
  }

  function frames(key, modified = true) {
    if (!key.endsWith('.spr')) return [key];
    if (modified && sprites.has(key)) return sprites.get(key);
    const ref = base.get(original(key));
    return ref ? readSprite(ref.read()) : [];
  }

  // Alias a lower mip only where needed. Other maps retain the full image.
  function mip(key) {
    const alias = '2' + key.slice(1);
    if (!textures.has(alias)) {
      check(!base.has(alias) && !tex.has(alias) && !skins.has(alias), 'Mip alias collision');
      const t = texture(tex.get(key), 1);
      add(alias, t.read);
      textures.set(alias, t);
    }
    return alias;
  }

  function weather(replacements) {
    for (const [name, image] of [['lightning1', 'lightning1'], ['stormyclouds1', 'stormy1']]) {
      const key = 'sprites/' + name + '.spr', alias = '2' + key.slice(1);
      const target = 'textures/sky/' + image + '.dtx', smaller = mip(target);
      check(!base.has(alias) && !tex.has(alias) && !tex.has(key), 'Unexpected sky sprite');
      const bytes = base.get(key).read();
      const seq = redirectSprite(bytes, n => n === target ? smaller : n);
      check(seq.includes(smaller), 'Missing sky frame');
      sprites.set(alias, seq);
      add(alias, () => bytes);
      replacements.set(target, smaller);
      replacements.set(key, alias);
    }
  }

  function allocate(name, layout) {
    const costs = new Map(), freq = new Map(), animated = new Set(), extra = new Set();
    const replacements = new Map();
    if (name === 'worlds/09_abandoned_buildings.dat') weather(replacements);
    const limit = (TARGETS[name.slice(0, -4)] ?? 72) * MiB;
    for (const s of layout.surfaces) {
      if (!s.faces || (s.flags & 20) || s.tex === 'default') continue;
      const spr = s.tex.endsWith('.spr');
      for (const k of frames(replacements.get(s.tex) ?? s.tex)) {
        const img = textures.get(k) ?? getStock(k);
        if (!img?.w || !img.h) continue;
        if (spr) animated.add(k);
        costs.set(k, img.w * img.h * 4);
        freq.set(k, (freq.get(k) ?? 0) + s.faces);
        if (!spr && (s.flags & 8) && !(img.flags & 2)) extra.add(k);
      }
    }
    for (const k of extra) costs.set(k, 2 * costs.get(k));
    let bytes = [...costs.values()].reduce((sum, n) => sum + n, 0);
    const choices = [];
    // Preserve prominent signs and frequently repeated surfaces where possible.
    const signage = /poster|sign|advert|machine|monitor|panel|buttons|letter|exit|keypad|face|screen|writing|notice|label|subway|mural|graff|map[0-9]/;
    for (const [key, cost] of costs) {
      if (!/^textures(_ao)?\//.test(key) || animated.has(key) || !tex.has(key)) continue;
      const t = textures.get(key), size = Math.max(t.w, t.h);
      if (size < 256) continue;
      let priority = (1 + Math.sqrt(freq.get(key))) * (t.w === t.h ? 1 : 1.04);
      if (size < 512) priority *= 1.6;
      if (signage.test(key)) priority *= 2.6;
      choices.push({ key, cost, score: priority / Math.sqrt(cost) });
    }
    choices.sort((a, b) => a.score - b.score || compareKey(a.key, b.key));
    for (const { key, cost } of choices) {
      if (bytes <= limit) break;
      replacements.set(key, mip(key));
      bytes -= 0.75 * cost;
    }
    check(bytes <= limit, 'Texture budget exceeded in ' + name);
    return replacements;
  }

  function convertMap(name, layout, replacements) {
    const source = base.get(name).read();
    const previous = geometry(source, name);
    const sameShape = m => m.models.length === previous.models.length &&
      m.surfaces.length === previous.surfaces.length;
    check(source.length === tex.get(name).size && sameShape(layout), 'Map revision ' + name);
    if (name === 'worlds_ao/gabby_cc_g.dat') fixChrome(source);
    const edits = [], scales = [];
    for (let i = 0; i < previous.surfaces.length; i++) {
      const s = previous.surfaces[i], hd = layout.surfaces[i];
      const key = replacements.get(hd.tex) ?? hd.tex;
      check(s.off === hd.off && s.end === hd.end && s.nameOff === hd.nameOff &&
        s.tex.length === key.length, 'Unexpected surface layout in ' + name);
      if (key !== s.tex) {
        check(original(hd.tex) === s.tex && key.slice(1) === s.tex.slice(1), 'Alias ' + key);
        source[s.nameOff] = key.charCodeAt(0);
      }

      // UVs in OpenBlood2 are divided by the first frame's actual dimensions.
      const first = frames(s.tex, false)[0], target = frames(key)[0];
      const before = getStock(first), after = textures.get(target) ?? getStock(target);
      let scale = 1;
      if (after?.w && after.h && before?.w && before.h) {
        scale = after.w / before.w;
        check([1, 2, 4, 8].includes(scale) && after.h / before.h === scale, 'Sprite scale ' + key);
      } else if (after?.w && before?.other) {
        scale = replacements.has(hd.tex) ? 2 : 4;
      }
      scales.push(scale);
      for (let j = 0; j < 3; j++) {
        check(s.u[j] * 4 === hd.u[j] && s.v[j] * 4 === hd.v[j], 'Unexpected UV basis in ' + name);
        const pos = s.off + 12 + j * 4;
        source.writeFloatLE(s.u[j] * scale, pos);
        source.writeFloatLE(s.v[j] * scale, pos + 12);
      }
      if (hd.param.includes('\0')) padded++;
      if (s.fx.trim().toLowerCase() === 'pan' && s.param && scale !== 1) {
        edits.push(scalePan(s, scale));
      }
    }

    const bytes = applyEdits(source, previous.models, edits);
    const result = geometry(bytes, name);
    check(sameShape(result) && bytes.readUInt32LE(8) === source.readUInt32LE(8) &&
      bytes.subarray(-24).equals(source.subarray(-24)), 'Map structure changed in ' + name);
    for (let i = 0; i < result.surfaces.length; i++) {
      const s = result.surfaces[i], old = previous.surfaces[i], mod = layout.surfaces[i];
      const scale = scales[i];
      check(s.tex === (replacements.get(mod.tex) ?? mod.tex) && !s.param.includes('\0') &&
        s.fx === old.fx && s.faces === old.faces && s.flags === old.flags &&
        s.u.every((x, j) => x === old.u[j] * scale && s.v[j] === old.v[j] * scale),
        'Surface verification failed in ' + name);
      if (s.fx.trim().toLowerCase() === 'pan') {
        const velocity = panVelocity(s);
        check(panVelocity(old).every((x, j) => Math.abs(x - velocity[j]) < 1e-7),
          'Pan speed changed in ' + name);
      }
    }
    return bytes;
  }

  for (const [name, entry] of tex) {
    if (!/^worlds(_ao)?\/[^/]+\.dat$/.test(name) ||
        name === 'worlds/drop.dat' || name === 'worlds/credits.dat') continue;
    // Plan the shared mip aliases in pack order even on a retail-only install.
    // Only read the original addon maps if the user supplied BLOOD2NM.REZ.
    const layout = geometry(entry.read(), name);
    const changes = allocate(name, layout);
    if (!expansion && addonResource(name)) continue;
    const bytes = convertMap(name, layout, changes);
    add(name, () => bytes);
    maps++;
    if (changes.size) adjusted++;
  }
  check(maps === (expansion ? 41 : 34), 'Unexpected single-player map count');
  const bundles = new Map([[RETAIL, []]]);
  if (expansion) bundles.set(ADDON, []);
  for (const entry of output.values()) {
    if (addonResource(entry.key)) {
      if (expansion) bundles.get(ADDON).push(entry);
    } else bundles.get(RETAIL).push(entry);
  }
  for (const [name, entries] of bundles) {
    check(entries.length === OUTPUTS.get(name)[2], 'Unexpected entry count for ' + name);
  }
  console.log('Checked ' + maps + ' maps, ' + adjusted + ' with per-map mip selection.');
  console.log('Rebuilt ' + padded + ' NUL-padded parameters, corrected ' + corrected +
    ' mip counts and ' + masks + ' opaque masks.');
  if (expansion) console.log('Spooky Mansion uses the three-object Chrome compatibility fix.');
  return bundles;
}

// Output is restricted to DTX, SPR and DAT. All timestamps, descriptions
// and IDs are deterministic. Nothing is extracted to a source directory.
function word(n) {
  const b = Buffer.alloc(4);
  b.writeUInt32LE(n);
  return b;
}

function cstring(text) {
  return Buffer.from(text + '\0', 'latin1');
}

function writeRez(filename, entries) {
  const folder = () => ({ sub: new Map(), files: [] });
  const root = folder(), keys = new Set();
  let dirMax = 0, nameMax = 0;
  for (const entry of entries) {
    const k = entry.key;
    check(/^[a-z0-9 _!&$%#,+.'()\[\]@/-]+\.(dat|spr|dtx)$/.test(k) &&
      !k.includes('..') && !keys.has(k) && !k.startsWith('/'), 'Invalid output key ' + k);
    keys.add(k);
    const parts = k.toUpperCase().split('/'), file = parts.pop();
    let dir = root;
    for (const n of parts) {
      check(n && n !== '.' && n.length <= 255, 'Invalid directory name');
      dirMax = Math.max(dirMax, n.length + 1);
      if (!dir.sub.has(n)) dir.sub.set(n, folder());
      dir = dir.sub.get(n);
    }
    const dot = file.lastIndexOf('.'), stem = file.slice(0, dot), ext = file.slice(dot + 1);
    check(stem && stem.length <= 255, 'Invalid resource name');
    nameMax = Math.max(nameMax, stem.length + 1);
    dir.files.push({ entry, stem, ext });
  }

  const header = Buffer.alloc(HEADER);
  const title = 'Akven 1.4 - local OpenBlood2 data, private copy';
  header.write('\r\n' + 'REZ v1 - Local data overlay'.padEnd(60) + '\r\n' +
    title.padEnd(60) + '\r\n\x1a', 'ascii');
  let at = 0, id = 1;
  const fd = fs.openSync(filename, 'wx');
  function append(bytes) {
    check(bytes.length && at + bytes.length < 2 ** 31, 'Output exceeds REZ limit');
    check(fs.writeSync(fd, bytes, 0, bytes.length, at) === bytes.length, 'Incomplete write');
    at += bytes.length;
  }
  function payload(dir) {
    for (const f of dir.files) {
      const data = f.entry.read();
      check(data.length > 0 && data.length <= 32 * MiB, 'Invalid output size');
      if (f.ext === 'DTX') checkImage(data);
      f.pos = at;
      f.size = data.length;
      append(data);
    }
    for (const child of dir.sub.values()) payload(child);
  }
  function directory(dir) {
    const parts = [];
    for (const [name, child] of dir.sub) {
      const [pos, size] = directory(child);
      parts.push(word(1), word(pos), word(size), word(0), cstring(name));
    }
    for (const f of dir.files) {
      const type = Buffer.alloc(4);
      type.write(f.ext.split('').reverse().join(''));
      parts.push(word(0), word(f.pos), word(f.size), word(0), word(id++),
        type, word(0), cstring(f.stem), cstring(''));
    }
    const pos = at;
    append(Buffer.concat(parts));
    return [pos, at - pos];
  }
  try {
    append(header);
    payload(root);
    const end = at;
    const [pos, size] = directory(root);
    const fields = [1, pos, size, 0, end, 0, 0, dirMax, nameMax, 1];
    fields.forEach((v, i) => header.writeUInt32LE(v, 127 + 4 * i));
    header[167] = 1;
    check(fs.writeSync(fd, header, 0, HEADER, 0) === HEADER, 'Header write failed');
  } finally {
    fs.closeSync(fd);
  }
}

function checkDestination(out) {
  if (!fs.existsSync(out)) return;
  const s = fs.lstatSync(out);
  check(s.isDirectory() && !s.isSymbolicLink() && fs.readdirSync(out).length === 0,
    'Choose a new or empty output directory. Existing files are never replaced.');
}

function main(argv) {
  if (!argv.length || argv.includes('--help') || argv.includes('-h')) return console.log(HELP);
  if (argv.length === 1 && argv[0] === '--version') return console.log(VERSION);
  check(Number(process.versions.node.split('.')[0]) >= 22, 'Use Node.js 22 or newer');
  const opt = options(argv);
  switch (opt.mode) {
    case 'verify':
      verifyOutputs(opt.directory, opt.retailOnly);
      return console.log('Verified the requested reference archives.');
    case 'check':
      withInputs(opt, plan);
      return console.log('Input check complete. No output written.');
    case 'convert':
      return convert(opt);
    default:
      throw new Error('Unsupported operation');
  }
}

function convert(opt) {
  checkDestination(opt.out);
  withInputs(opt, inputs => {
    const bundles = plan(inputs);
    checkDestination(opt.out);
    fs.mkdirSync(opt.out, { recursive: true });
    checkDestination(opt.out);
    const space = fs.statfsSync(opt.out, { bigint: true });
    const required = [...bundles.keys()].reduce((sum, k) => sum + OUTPUTS.get(k)[0], 0);
    check(space.bavail * space.bsize >= BigInt(required + MiB), 'Insufficient output disk space');
    for (const [name, entries] of bundles) {
      console.log('Writing ' + name + ' (' + entries.length + ' resources)');
      writeRez(path.join(opt.out, name), entries);
    }
    verifyOutputs(opt.out, !inputs.expansion);
    console.log('Finished. Verified files in ' + opt.out);
    console.log('Use --rez with the absolute path to ' + RETAIL + '.');
    if (inputs.expansion) console.log('For Nightmares also use --nightmares and append --rez with ' + ADDON + '.');
  });
}

try {
  main(process.argv.slice(2));
} catch (error) {
  console.error('Conversion stopped. ' + error.message);
  console.error('Do not use any incomplete output. Run --help for usage.');
  process.exitCode = 1;
}
