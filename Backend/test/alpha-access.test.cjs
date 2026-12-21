const assert = require('node:assert/strict');
const { test } = require('node:test');
const { AlphaAccess } = require('../dist/alpha-access');

test('private Alpha mode rejects malformed mode and fails closed without invited emails', () => {
  assert.throws(() => new AlphaAccess({ ALPHA_PRIVATE_MODE: 'yes' }), /true ou false/);
  assert.throws(() => new AlphaAccess({ ALPHA_PRIVATE_MODE: 'true' }), /ALPHA_ALLOWED_EMAILS/);
});

test('private Alpha only permits normalized invited emails for registration and login', () => {
  const alpha = new AlphaAccess({
    ALPHA_PRIVATE_MODE: 'true',
    ALPHA_ALLOWED_EMAILS: ' One@Example.test, two@example.test\n',
  });
  assert.equal(alpha.isAllowed('one@example.test'), true);
  assert.equal(alpha.isAllowed('TWO@EXAMPLE.TEST'), true);
  assert.equal(alpha.isAllowed('stranger@example.test'), false);
  assert.doesNotThrow(() => alpha.assertRegistrationAllowed('ONE@example.test'));
  assert.throws(() => alpha.assertRegistrationAllowed('stranger@example.test'), { status: 403 });
});

test('public mode preserves the existing registration and login policy', () => {
  const alpha = new AlphaAccess({ ALPHA_PRIVATE_MODE: 'false' });
  assert.equal(alpha.isAllowed('anyone@example.test'), true);
  assert.doesNotThrow(() => alpha.assertRegistrationAllowed('anyone@example.test'));
});
