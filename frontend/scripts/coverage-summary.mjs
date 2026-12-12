// Prints the specs' coverage as a Markdown table, for the CI run's summary page (README §11, §13; teacher's review,
// action 4). Run from frontend/ after `npm test`: `node scripts/coverage-summary.mjs >> "$GITHUB_STEP_SUMMARY"`.
// It reads coverage-summary.json, which Vitest writes with the `json-summary` reporter (angular.json, test target).
// Frontend coverage is reported, not gated (D33): this never fails on a percentage, only when the file is missing.
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const file = join('coverage', 'campus-canteen-web', 'coverage-summary.json');

if (!existsSync(file)) {
  console.error(`No ${file}: run npm test first.`);
  process.exit(1);
}

const { total } = JSON.parse(readFileSync(file, 'utf8'));
const rows = [
  ['Statements', total.statements],
  ['Branches', total.branches],
  ['Functions', total.functions],
  ['Lines', total.lines],
];

console.log('## Frontend coverage (Vitest specs, reported, not gated)');
console.log('');
console.log('| Metric | Covered | Total | % |');
console.log('| --- | ---: | ---: | ---: |');
for (const [name, metric] of rows) {
  console.log(`| ${name} | ${metric.covered} | ${metric.total} | ${metric.pct} % |`);
}
console.log('');
console.log('The full HTML report is the run\'s `frontend-coverage-report` artifact.');
