/** @type {import('tailwindcss').Config} */
export default {
  content: [
    "./index.html",
    "./src/**/*.{js,jsx,ts,tsx}",
  ],
  theme: {
    extend: {
      // The names say what each color is for. Every text pair has a contrast of at least 4.5 to 1.
      colors: {
        ink: '#14211b',
        soft: '#4d5a54',
        ground: '#eef1ef',
        rule: '#cfd6d2',
        grass: { DEFAULT: '#175f42', dark: '#14553b' },
        sun: '#ffd23f',
        paid: '#0b7a3b',
        owed: '#b3261e',
      },
      fontFamily: {
        sans: ['"IBM Plex Sans Condensed"', '"Arial Narrow"', 'Arial', 'sans-serif'],
      },
    },
  },
  plugins: [],
}
