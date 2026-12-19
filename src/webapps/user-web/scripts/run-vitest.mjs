import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const canonicalCwd = fs.realpathSync.native(process.cwd());
process.chdir(canonicalCwd);

const vitestEntry = path.join(canonicalCwd, 'node_modules', 'vitest', 'vitest.mjs');
await import(pathToFileURL(vitestEntry).href);
