// These tests check competing triggers, boundaries, and the return timer.
// Run: node --test test-logic.cjs
const { test } = require('node:test');
const assert = require('node:assert/strict');
const { chooseMode, canPlaySound, randomBreak } = require('./dist/logic.js');
const base = { paused: false, mode: 'cozy', quiet: false, sound: false, idleSeconds: 0, mischief: 65 };
test('a new buddy stays cozy before the idle threshold', () => {
  assert.equal(chooseMode({ ...base, idleSeconds: 7.99 }), 'cozy');
});
test('eight seconds AND high mischief trigger a prank', () => {
  assert.equal(chooseMode({ ...base, idleSeconds: 8 }), 'mischief');
});
test('the 59/60 boundary changes attention-seeking to mischief', () => {
  assert.equal(chooseMode({ ...base, idleSeconds: 8, mischief: 59 }), 'bored');
  assert.equal(chooseMode({ ...base, idleSeconds: 8, mischief: 60 }), 'mischief');
});
test('quiet wins even with maximum mischief and a long idle time', () => {
  assert.equal(chooseMode({ ...base, quiet: true, idleSeconds: 100, mischief: 100 }), 'quiet');
});
test('reactions and breaks finish even when quiet changes', () => {
  for (const mode of ['reacting', 'away']) assert.equal(chooseMode({ ...base, mode, quiet: true, idleSeconds: 20 }), mode);
});
test('pause freezes the current state despite new inputs', () => {
  assert.equal(chooseMode({ ...base, paused: true, mode: 'bored', quiet: true }), 'bored');
});
test('return with cleared idle time becomes cozy or quiet', () => {
  assert.equal(chooseMode({ ...base, mode: 'cozy', idleSeconds: 0 }), 'cozy');
  assert.equal(chooseMode({ ...base, mode: 'cozy', idleSeconds: 0, quiet: true }), 'quiet');
});
test('sound needs opt-in and is suppressed by quiet or pause', () => {
  assert.equal(canPlaySound(base), false);
  assert.equal(canPlaySound({ ...base, sound: true }), true);
  assert.equal(canPlaySound({ ...base, sound: true, quiet: true }), false);
  assert.equal(canPlaySound({ ...base, sound: true, paused: true }), false);
});
test('random return spans five through ten seconds inclusively', () => {
  assert.equal(randomBreak(() => 0), 5);
  assert.equal(randomBreak(() => .999999), 10);
  for (let value = 0; value < 1; value += .01) {
    const seconds = randomBreak(() => value);
    assert.ok(Number.isInteger(seconds) && seconds >= 5 && seconds <= 10);
  }
});
