// ESLint for the frontend (D69, the teacher's review MAJ-02): angular-eslint's recommended rules for TypeScript and
// templates, its accessibility rules for templates (WCAG 2.2 AA, Sprint 7 item 5), and typescript-eslint's recommended
// rules. `npm run lint` must pass with no error and no warning; CI runs it. A rule turned off says why on its line.
import eslint from '@eslint/js';
import angular from 'angular-eslint';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  { ignores: ['dist/', 'coverage/', '.angular/', 'node_modules/', 'playwright-report*/', 'test-results*/'] },
  {
    files: ['**/*.ts'],
    extends: [eslint.configs.recommended, ...tseslint.configs.recommended, ...angular.configs.tsRecommended],
    processor: angular.processInlineTemplates,
    rules: {
      // Components and directives start with cc (rule 7 of the angular-frontend skill). The base components that keep a
      // native element (button[ccButton], table[ccTable]) are attributes on it, each marked where it is declared.
      '@angular-eslint/component-selector': ['error', { type: 'element', prefix: 'cc', style: 'kebab-case' }],
      '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix: 'cc', style: 'camelCase' }],
      '@angular-eslint/component-class-suffix': 'error',
      '@typescript-eslint/no-non-null-assertion': 'error',
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_' }]
    }
  },
  {
    files: ['**/*.spec.ts', 'src/testing/**/*.ts', 'e2e/**/*.ts', 'e2e-late/**/*.ts'],
    rules: {
      // A test states what it arranged: a value it just built is there, and an assertion fails clearly if not.
      '@typescript-eslint/no-non-null-assertion': 'off'
    }
  },
  {
    files: ['**/*.html'],
    extends: [...angular.configs.templateRecommended, ...angular.configs.templateAccessibility],
    rules: {
      // These buttons write their own content (the reveal button its eye and name, the pickup window its times and
      // places): an empty <button ccReveal> in a template is not an empty button.
      '@angular-eslint/template/elements-content': ['error', { allowList: ['ccReveal', 'ccWindowSlot'] }]
    }
  }
);
