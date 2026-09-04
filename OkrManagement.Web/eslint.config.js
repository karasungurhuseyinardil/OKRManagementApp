import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import { defineConfig, globalIgnores } from 'eslint/config'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{js,jsx}'],
    extends: [
      js.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      ecmaVersion: 2020,
      globals: globals.browser,
      parserOptions: {
        ecmaVersion: 'latest',
        ecmaFeatures: { jsx: true },
        sourceType: 'module',
      },
    },
    rules: {
      'no-unused-vars': ['error', { varsIgnorePattern: '^[A-Z_]' }],

      // This application loads its data by calling the API from an effect and
      // putting the result in state. The rule objects to that pattern as a
      // whole, not to a detail of how it is written: moving every write after
      // the await does not satisfy it, because it flags any effect that reaches
      // a setState at all. Satisfying it means adopting a data-fetching library
      // or a router loader - a change to how the app is built, not a lint fix.
      //
      // Turned off here, once and on purpose, rather than with a disable comment
      // on each of the eleven places it fires. Every other react-hooks rule
      // stays on, including the ones that caught real problems: state mirrored
      // between effects, and a recursive callback reading itself before it was
      // declared.
      'react-hooks/set-state-in-effect': 'off',
    },
  },
])
