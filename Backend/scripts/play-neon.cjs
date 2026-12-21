const { inspect, report } = require('./neon.cjs');

async function start() {
  await inspect(true);
  const app = await require('../dist/app').createApp();
  await app.listen(3000, '127.0.0.1');
}
start().catch(error => {
  report(error);
  process.exit(1);
});
