// Optional smoke tests. Run with node --test converter.test.mjs.
// Uses only synthetic inputs unless you supply the environment variables below.
import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const cli = fileURLToPath(new URL('./openblood2-hd.mjs', import.meta.url));

function run(...args) {
  const result = spawnSync(process.execPath, [cli, ...args], {
    encoding: 'utf8',
    windowsHide: true,
    timeout: 180000
  });
  assert.ifError(result.error);
  assert.notEqual(result.status, null, 'CLI stopped by a signal');
  return result;
}

function fixture(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'openblood2 test '));
  const created = new Map();
  t.after(() => {
    // Only remove the tiny files created by this fixture.
    for (const [file, contents] of created) {
      assert.equal(fs.readFileSync(file, 'utf8'), contents);
      fs.unlinkSync(file);
    }
    fs.rmdirSync(dir);
  });
  return {
    dir,
    file(name, contents) {
      const file = path.join(dir, name);
      fs.writeFileSync(file, contents, { flag: 'wx' });
      created.set(file, contents);
    }
  };
}

test('help and version work without commercial data', () => {
  for (const args of [[], ['--help'], ['-h']]) {
    const result = run(...args);
    assert.equal(result.status, 0);
    assert.match(result.stdout, /--game DIR/);
  }
  assert.equal(run('--version').stdout.trim(), '1.0.0');
});

test('rejects typos, duplicate and conflicting options', () => {
  for (const args of [
    ['--out'],
    ['--game', '--pack'],
    ['--game', 'one', '--game', 'two'],
    ['--verify', 'one', '--game', 'two'],
    ['--gam', 'typo']
  ]) {
    assert.equal(run(...args).status, 1);
  }
});

test('a missing source must not create output', t => {
  const { dir } = fixture(t);
  const target = path.join(dir, 'new directory');
  const result = run('--game', dir, '--out', target);
  assert.equal(result.status, 1);
  assert.match(result.stderr, /Missing BLOOD2\.REZ/);
  assert.equal(fs.existsSync(target), false);
});

test('rejects an incorrect file before trying to parse it', t => {
  const f = fixture(t);
  f.file('Blood2.rez', 'synthetic input');
  const result = run('--game', f.dir, '--check');
  assert.equal(result.status, 1);
  assert.match(result.stderr, /unexpected size/);
});

test('refuses to write into a populated directory', t => {
  const f = fixture(t);
  f.file('Akven-OB2.REZ', 'keep this file');
  const result = run('--game', f.dir, '--out', f.dir);
  assert.equal(result.status, 1);
  assert.match(result.stderr, /new or empty/);
});

test('verification rejects truncated output', t => {
  const f = fixture(t);
  f.file('Akven-OB2.REZ', 'short');
  const result = run('--verify', f.dir);
  assert.equal(result.status, 1);
  assert.match(result.stderr, /unexpected size/);
});

const game = process.env.OB2_TEST_GAME;
const pack = process.env.OB2_TEST_PACK;
const output = process.env.OB2_TEST_OUTPUT;

test('optional local archive checks', { skip: !game }, () => {
  const flags = ['--game', game, '--check'];
  if (pack) flags.push('--pack', pack);
  const regular = run(...flags);
  assert.equal(regular.status, 0, regular.stderr);
  assert.match(regular.stdout, /Checked (34|41) maps/);
  const retail = run(...flags, '--retail-only');
  assert.equal(retail.status, 0, retail.stderr);
  assert.match(retail.stdout, /Checked 34 maps/);
});

test('optional existing conversion matches the reference', { skip: !output }, () => {
  const args = ['--verify', output];
  if (!fs.existsSync(path.join(output, 'Akven-NM.REZ'))) args.push('--retail-only');
  const result = run(...args);
  assert.equal(result.status, 0, result.stderr);
  assert.match(result.stdout, /Verified the requested reference archives/);
});
