/**
 * The design tokens (README §8.5, frontend-design skill): "Corporate Memphis served on a canteen tray". Flat colour fields
 * and crisp ink outlines instead of soft shadows; the colours are named for the canteen, not for their hue.
 * @type {import('tailwindcss').Config}
 */
module.exports = {
  content: ['./src/**/*.{html,ts}'],
  theme: {
    extend: {
      colors: {
        /** Page background: the cool white of canteen tiles. */
        tile: '#F3F5FA',
        /** Text and outlines: deep indigo. */
        ink: '#1E1B4B',
        /** Secondary text on tile or white (6:1 on tile). */
        muted: '#57557A',
        /** Primary actions and the meal ticket. */
        tray: { DEFAULT: '#3B4CCA', dark: '#2C3AA6', soft: '#E4E7FB' },
        /** Open, available, picked up. Used as a fill under ink text. */
        mint: { DEFAULT: '#6FD3B0', soft: '#DDF5EC' },
        /** Highlights: the chosen day and window, keyboard focus. Used as a fill under ink text. */
        mustard: { DEFAULT: '#FFC94A', soft: '#FFF1CC' },
        /** States only: sold out, closed, errors. `ink` is its readable text shade. */
        tomato: { DEFAULT: '#F25C54', soft: '#FDE3E1', ink: '#B3261E' },
        /** A fifth shape colour for the dish plates and the illustration. */
        lilac: '#B9A7FF'
      },
      fontFamily: {
        display: ['"Bricolage Grotesque Variable"', 'ui-sans-serif', 'system-ui', 'sans-serif'],
        sans: ['"Instrument Sans Variable"', 'ui-sans-serif', 'system-ui', 'sans-serif']
      },
      boxShadow: {
        /** The one shadow: a flat offset in ink, for the meal ticket and open menus only. */
        flat: '5px 5px 0 0 #1E1B4B'
      }
    }
  },
  plugins: []
};
