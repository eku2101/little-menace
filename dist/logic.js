/* THE BUDDY'S BRAIN
 * Inputs change state. These rules combine the inputs to pick a response.
 * This file works in a browser and in Node, so the rules can be tested.
 */
(function (root) {
  'use strict';
  const IDLE_SECONDS = 8;
  const CHAOS_THRESHOLD = 60;

  function chooseMode(state) {
    // Priority 1: pause freezes the current behavior.
    if (state.paused) return state.mode;

    // Priority 2: finish a reaction or break before choosing a new mood.
    if (state.mode === 'reacting' || state.mode === 'away') return state.mode;

    // Priority 3: the user's boundary overrides the mischief slider.
    if (state.quiet) return 'quiet';

    // Priority 4: combine time without attention AND mischief level.
    if (state.idleSeconds >= IDLE_SECONDS) {
      if (state.mischief >= CHAOS_THRESHOLD) return 'mischief';
      return 'bored';
    }
    return 'cozy';
  }

  function canPlaySound(state) {
    return state.sound && !state.quiet && !state.paused;
  }

  function randomBreak(random = Math.random) {
    // Integer duration from 5 through 10 seconds, inclusive.
    return 5 + Math.floor(random() * 6);
  }

  const rules = { IDLE_SECONDS, CHAOS_THRESHOLD, chooseMode, canPlaySound, randomBreak };
  if (typeof module !== 'undefined' && module.exports) module.exports = rules;
  else root.BuddyRules = rules;
})(typeof window !== 'undefined' ? window : globalThis);
