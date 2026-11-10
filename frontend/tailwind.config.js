/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./src/**/*.{html,ts}'],
  theme: {
    extend: {
      colors: {
        ink: '#17202a',
        muted: '#697586',
        brand: '#ef6c43',
        'brand-dark': '#d95732',
        canvas: '#f8f9fa'
      },
      boxShadow: {
        card: '0 12px 30px rgba(23, 32, 42, 0.06)',
        panel: '0 18px 50px rgba(23, 32, 42, 0.08)'
      }
    }
  },
  plugins: []
};
