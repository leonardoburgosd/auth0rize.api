// Dependencies in this project are installed with pnpm (see "packageManager").
// The npm lockfile was removed, so an `npm install` would resolve a different
// tree than pnpm-lock.yaml and could reintroduce patched packages.
// Set SKIP_PACKAGE_MANAGER_CHECK=1 to bypass this check.
const userAgent = process.env.npm_config_user_agent ?? '';
const isGlobalInstall = process.env.npm_config_global === 'true';
const allowed =
  process.env.SKIP_PACKAGE_MANAGER_CHECK === '1' ||
  isGlobalInstall ||
  userAgent === '' ||
  userAgent.startsWith('pnpm/');

if (!allowed) {
  console.error('');
  console.error('This project must be installed with pnpm, not npm.');
  console.error('');
  console.error('  corepack enable');
  console.error('  pnpm install');
  console.error('');
  process.exit(1);
}
