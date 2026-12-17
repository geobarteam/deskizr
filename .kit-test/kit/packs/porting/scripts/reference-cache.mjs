#!/usr/bin/env node
// The reference run's cache (kit 3.27.0, pack porting, PortLessons BR-45): a stamp per result the reference run made, so a
// Build or a Reset that would make the same result again keeps it. Installed as <project>/scripts/reference-cache.mjs; the
// scripts under the port folder's reference/ import it, or run it from the command line.
//
// A stamp is the hash of what decides the result: for the Build, the recorded commit and the build's own options; for the
// data the parity tests use, the commit, the settings the Reset writes, the seeding's version and, when the original's seed
// takes its dates from the clock, the local date. The stamp file stands in the reference state folder, outside the original.
// A result is up to date only when its stamp file holds the same stamp, every path it needs is there and nothing forces it
// again (--force for a build, --seed for the data). A script removes the stamp before it makes the result, and records it
// only after the result was made well, so a failure leaves none. Proven in the Deskizr port: a reference gate from 4 to 10
// minutes down to about 30 seconds, a demo Reset from 53 seconds down to 1.
//
//   node scripts/reference-cache.mjs check <stamp-file> <stamp> [--force] [--needs <path>...]
//                                       exit 0 up to date, 1 not (the line says why)
//   node scripts/reference-cache.mjs record <stamp-file> <stamp>
//   node scripts/reference-cache.mjs forget <stamp-file>
//   node scripts/reference-cache.mjs stamp <json>      prints the stamp of the parts

import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

/** The stamp of a result: the SHA-256, in hex, of its parts as JSON. */
export function stampOf(parts) {
  return createHash('sha256').update(JSON.stringify(parts)).digest('hex');
}

/**
 * Whether a result is up to date: { fresh, why }. Not when forced, when its stamp file is missing or holds another stamp,
 * or when a path it needs (its build output, its snapshot) is missing.
 */
export function cached(stampFile, stamp, { force = false, needs = [] } = {}) {
  if (force) return { fresh: false, why: 'forced' };
  if (!existsSync(stampFile)) return { fresh: false, why: 'no stamp' };
  if (readFileSync(stampFile, 'utf8').trim() !== stamp) return { fresh: false, why: 'the stamp differs' };
  const missing = needs.find((path) => !existsSync(path));
  if (missing !== undefined) return { fresh: false, why: `missing ${missing}` };
  return { fresh: true, why: 'up to date' };
}

/** Writes the stamp of a result made well. */
export function record(stampFile, stamp) {
  mkdirSync(dirname(stampFile), { recursive: true });
  writeFileSync(stampFile, `${stamp}\n`);
}

/** Removes a result's stamp: before the result is made again, so a failure leaves none. */
export function forget(stampFile) {
  rmSync(stampFile, { force: true });
}

/**
 * The hash of files and folders (each folder walked, the names in `skip` left out at any depth), paths and contents in a
 * stable order; null when a path is missing, so no result is trusted on it.
 */
export function hashFiles(paths, { skip = [] } = {}) {
  const left = new Set(skip);
  const files = [];
  const walk = (path) => {
    if (statSync(path).isDirectory()) {
      for (const name of readdirSync(path)) if (!left.has(name)) walk(join(path, name));
    } else files.push(path);
  };
  for (const path of paths) {
    if (!existsSync(path)) return null;
    walk(path);
  }
  const hash = createHash('sha256');
  for (const file of files.map((f) => f.split('\\').join('/')).sort()) hash.update(file).update('\0').update(readFileSync(file)).update('\0');
  return hash.digest('hex');
}

/** The local date, yyyy-mm-dd: part of a data stamp when the original's seed takes its dates from the clock. */
export function localDate(date = new Date()) {
  const two = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`;
}

const USAGE = 'Usage: node scripts/reference-cache.mjs check <stamp-file> <stamp> [--force] [--needs <path>...] | record <stamp-file> <stamp> | forget <stamp-file> | stamp <json>';

function main(argv) {
  const [command, file, stamp, ...rest] = argv;
  if (command === 'check' && file && stamp) {
    const needsAt = rest.indexOf('--needs');
    const needs = needsAt < 0 ? [] : rest.slice(needsAt + 1).filter((a) => !a.startsWith('--'));
    const { fresh, why } = cached(file, stamp, { force: rest.includes('--force'), needs });
    console.log(fresh ? 'reference-cache: up to date' : `reference-cache: not up to date (${why})`);
    return fresh ? 0 : 1;
  }
  if (command === 'record' && file && stamp) {
    record(file, stamp);
    return 0;
  }
  if (command === 'forget' && file) {
    forget(file);
    return 0;
  }
  if (command === 'stamp' && file) {
    try {
      console.log(stampOf(JSON.parse(file)));
      return 0;
    } catch (error) {
      console.error(`reference-cache: the parts are not JSON: ${error.message}`);
      return 2;
    }
  }
  console.error(USAGE);
  return 2;
}

const isMain = process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) process.exit(main(process.argv.slice(2)));
