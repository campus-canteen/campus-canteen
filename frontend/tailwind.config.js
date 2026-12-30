/**
 * The design tokens of D43, "the serving line" (README §8.5). Every colour is a CSS variable from src/styles.css, so the
 * light and dark themes switch without a `dark:` variant; the palette, radii and shadows replace Tailwind's defaults
 * (not extend them), so a raw colour, a soft round card or a hard offset shadow cannot creep back in.
 * @type {import('tailwindcss').Config}
 */
const token = name => `rgb(var(--${name}) / <alpha-value>)`;

module.exports = {
  content: ['./src/**/*.{html,ts}'],
  theme: {
    colors: {
      transparent: 'transparent',
      current: 'currentColor',
      /** Steel: the page, the raised pan, the sunken well (inputs, tracks), the hairline rim and the control rim. */
      canvas: token('canvas'),
      surface: token('surface'),
      sunken: token('sunken'),
      rim: { DEFAULT: token('rim'), strong: token('rim-strong') },
      /** Text: graphite on steel (light) or warm white on steel-black (dark). */
      fg: { DEFAULT: token('fg'), muted: token('fg-muted') },
      /** The primary action: the text colour as a fill, with `on-action` text on it. */
      action: token('action'),
      'on-action': token('on-action'),
      /** Food, by category: the only saturated colour, and it always means food (a pan's fill, a category mark). */
      soup: token('soup'),
      main: token('main'),
      side: token('side'),
      dessert: token('dessert'),
      /** State: each `DEFAULT` is readable text on its `soft` ground and on `surface`. */
      danger: { DEFAULT: token('danger'), soft: token('danger-soft') },
      ok: { DEFAULT: token('ok'), soft: token('ok-soft') },
      closed: { DEFAULT: token('closed'), soft: token('closed-soft') },
      soldout: { DEFAULT: token('soldout'), soft: token('soldout-soft') },
      /** Charts (D51): two steps of one steel blue for plain series, and the grid's hairline. Read by the chart theme. */
      chart: { 1: token('chart-1'), 2: token('chart-2'), grid: token('chart-grid') },
      /** What dims the page behind a dialog or the open rail: darker than the page in both themes. */
      scrim: 'var(--scrim)',
      /** The ticket's QR code (D64): dark on light in both themes, so a camera reads it. */
      qr: { ink: token('qr-ink'), paper: token('qr-paper') }
    },
    /** Tight radii, as on a gastronorm pan: 3 px for pans, chips and controls, 4 px for panels. */
    borderRadius: { none: '0', sm: '2px', DEFAULT: '3px', lg: '4px', full: '9999px' },
    /** `current` is the current page's 2 px mark at the edge of its row in the staff rail. */
    boxShadow: { none: 'none', lift: 'var(--lift)', current: 'inset 2px 0 0 rgb(var(--action))' },
    fontFamily: {
      display: ['"Archivo Variable"', 'ui-sans-serif', 'system-ui', 'sans-serif'],
      sans: ['"Public Sans Variable"', 'ui-sans-serif', 'system-ui', 'sans-serif']
    },
    extend: {
      /** A control's height: 44 px for a finger, 36 px on a wide screen with a mouse (styles.css, --tap). */
      height: { tap: 'var(--tap)', 'tap-lg': 'calc(var(--tap) + .5rem)' },
      width: { tap: 'var(--tap)' },
      minHeight: { tap: 'var(--tap)', 'tap-sm': 'var(--tap-sm)' },
      minWidth: { tap: 'var(--tap)' },
      /** The page widths, and no others: the staff's pages, a student's lists and forms, the menu beside its ticket. */
      maxWidth: { staff: '87.5rem', student: '68.75rem', menu: '97.5rem' },
      /** Sizes that follow the same switch: the page's title, a section's, a figure, and the text typed in a field. */
      fontSize: {
        page: ['var(--text-page)', { lineHeight: '1.15' }],
        section: ['var(--text-section)', { lineHeight: '1.3' }],
        figure: ['var(--text-figure)', { lineHeight: '1.1' }],
        control: ['var(--text-control)', { lineHeight: '1.5rem' }]
      },
      /**
       * Motion (D43, D51): quick feedback, base for a control's change, reveal for what arrives, count for a number
       * counting up; one confident ease-out. The values are styles.css's --motion-* and shared/ui/motion.ts's MOTION;
       * reduced motion switches all of it off (styles.css).
       */
      transitionDuration: { quick: '120ms', base: '200ms', reveal: '400ms', count: '800ms' },
      transitionTimingFunction: { out: 'cubic-bezier(0.16, 1, 0.3, 1)' },
      /**
       * reveal: what arrives. print (UI5): the order's ticket slides down out of the counter's slot when an order is
       * placed or changed, its clip widening past the panel so the lift shadow shows at the end. pulse-once (UI5): a
       * number that changed on a live page, a ring in the action colour inside the tile's edge that fades, once.
       */
      keyframes: {
        reveal: { from: { opacity: '0', transform: 'translateY(6px)' }, to: { opacity: '1', transform: 'none' } },
        print: {
          from: { clipPath: 'inset(-3rem -3rem 100% -3rem)', transform: 'translateY(-2rem)' },
          to: { clipPath: 'inset(-3rem -3rem -3rem -3rem)', transform: 'none' }
        },
        'pulse-once': {
          from: { boxShadow: 'inset 0 0 0 2px rgb(var(--action) / .6)' },
          to: { boxShadow: 'inset 0 0 0 2px rgb(var(--action) / 0)' }
        }
      },
      animation: {
        reveal: 'reveal 400ms cubic-bezier(0.16, 1, 0.3, 1) both',
        print: 'print 800ms cubic-bezier(0.16, 1, 0.3, 1) both',
        'pulse-once': 'pulse-once 800ms cubic-bezier(0.16, 1, 0.3, 1) 1'
      }
    }
  },
  plugins: []
};
