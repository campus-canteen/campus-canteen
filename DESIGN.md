---
name: CampusCanteen
description: A campus canteen's pre-order app, designed as the canteen's serving line (D43).
colors:
  steel-counter: "#E4E8EC"
  steel-pan: "#F7F8F9"
  steel-well: "#D9DEE3"
  hairline-rim: "#B4BCC5"
  control-rim: "#69737E"
  graphite: "#1B2026"
  graphite-muted: "#4A535D"
  action: "#1B2026"
  on-action: "#F7F8F9"
  saffron-soup: "#9E6812"
  paprika-main: "#C0461C"
  herb-side: "#3E7B35"
  beet-dessert: "#A23B6B"
  danger: "#B42318"
  danger-soft: "#FBE3E0"
  ok: "#17694F"
  ok-soft: "#DCF0E7"
  closed: "#3D4A63"
  closed-soft: "#DFE4EE"
  soldout: "#4A535D"
  soldout-soft: "#E9ECEF"
  chart-1: "#1E3F66"
  chart-2: "#5A86B6"
  chart-grid: "#D3D9DF"
  chart-cat-1: "#1E3F66"
  chart-cat-2: "#D0661A"
  chart-cat-3: "#0B8276"
  chart-cat-4: "#7A4FC9"
  chart-cat-5: "#C13A6A"
  chart-cat-6: "#8C7A00"
  chart-cat-7: "#3A8FD0"
  chart-cat-8: "#3D8A2A"
  qr-ink: "#1B2026"
  qr-paper: "#FFFFFF"
typography:
  display:
    fontFamily: "Archivo Variable, ui-sans-serif, system-ui, sans-serif"
    fontSize: "3rem"
    fontWeight: 700
    lineHeight: 1
    fontVariation: "'wdth' 87.5"
    fontFeature: "'tnum'"
  headline:
    fontFamily: "Archivo Variable, ui-sans-serif, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 700
    lineHeight: 1.2
    fontVariation: "'wdth' 87.5"
  title:
    fontFamily: "Archivo Variable, ui-sans-serif, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 700
    lineHeight: 1.375
    fontVariation: "'wdth' 87.5"
  body:
    fontFamily: "Public Sans Variable, ui-sans-serif, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
    fontFeature: "'tnum'"
  label:
    fontFamily: "Public Sans Variable, ui-sans-serif, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 600
    lineHeight: 1.25
rounded:
  sm: "2px"
  DEFAULT: "4px"
  md: "6px"
  lg: "8px"
spacing:
  tap: "44px"
  control-x: "16px"
  pan: "16px"
  panel: "24px"
components:
  button-primary:
    backgroundColor: "{colors.action}"
    textColor: "{colors.on-action}"
    rounded: "{rounded.DEFAULT}"
    padding: "0 16px"
    height: "44px"
  button-secondary:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.graphite}"
    rounded: "{rounded.DEFAULT}"
    padding: "0 16px"
    height: "44px"
  button-secondary-hover:
    backgroundColor: "{colors.steel-well}"
  button-danger:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.danger}"
    rounded: "{rounded.DEFAULT}"
  button-danger-hover:
    backgroundColor: "{colors.danger-soft}"
  button-disabled:
    backgroundColor: "{colors.steel-well}"
    textColor: "{colors.graphite-muted}"
  chip:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.graphite}"
    rounded: "{rounded.DEFAULT}"
    padding: "0 16px"
    height: "44px"
  chip-pressed:
    backgroundColor: "{colors.action}"
    textColor: "{colors.on-action}"
  input:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.graphite}"
    rounded: "{rounded.DEFAULT}"
    padding: "0 12px"
    height: "44px"
  pan:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.graphite}"
    rounded: "{rounded.DEFAULT}"
    padding: "{spacing.pan}"
  panel:
    backgroundColor: "{colors.steel-pan}"
    rounded: "{rounded.lg}"
    padding: "{spacing.panel}"
  window-slot:
    backgroundColor: "{colors.steel-pan}"
    textColor: "{colors.graphite}"
    rounded: "{rounded.DEFAULT}"
    height: "44px"
  window-slot-chosen:
    backgroundColor: "{colors.action}"
    textColor: "{colors.on-action}"
---

# Design System: CampusCanteen

The design of the web app in `frontend/`, as built in Sprint 5 (steps A1 to A4 of the UI overhaul's step plan, a local file since D48) and reviewed in A5. The decision is D43 (README §15, `docs/adr/043-the-ui-design-the-serving-line.md`); the product facts are in `PRODUCT.md` and the direction contract in `.impeccable/surfaces/app.md`. The tokens live in code: `frontend/src/styles.css` (both themes) and `frontend/tailwind.config.js`; where this file and the code disagree, the code is right and this file is fixed. The frontmatter holds the light theme; the dark values are under *Colors*.

## Overview

**Creative north star: the serving line.** The app is the canteen's own counter: every dish is a pan on it, and the pan's fill is the portions left out of those cooked, so the hard rule that stock never goes below zero (R4) is something a student sees, not reads. Brushed steel and lamp-warm food: cool steel ground, graphite text and hairline rims in light; steel-black under warm counter light in dark. Calm and dense for the staff, quick to read on a phone for the students.

It refuses the food-delivery default (white photo cards, star ratings, one orange accent) and the look it replaced (D41: too playful for working screens, dated, not recognisably a canteen). There is no photography of the dishes, so food is carried by colour and by the pan, never by a stock picture.

Mode: Operate everywhere. People come to get a job done: order lunch before the cutoff, publish a menu, read a report, manage an account.

## Colors

Every colour is a CSS variable stored as RGB channels (Tailwind's opacity modifiers work on them); `tailwind.config.js` **replaces** Tailwind's palette, so no raw colour can be used. The theme follows the device unless the user picks *Light* or *Dark* (`ThemeStore`, `data-theme` on `<html>`). Contrast is checked by `src/styles.contrast.spec.ts` in both themes: text pairs at 4.5:1 or more, fills, control rims and the focus ring at 3:1 or more.

### Primary
- **Graphite action** (`action`, light `#1B2026`, dark `#EEECE7`): the primary button and every chosen thing (a chip, a pickup window, the current page in the staff rail). It is the text colour used as a fill, so the one strong mark on a screen is always "this is the action" or "this is chosen", never decoration. Text on it is `on-action` (`#F7F8F9` / `#15181B`).

### Secondary: food, by category
- **Saffron** (`soup`, `#9E6812` / `#E8B04A`), **paprika** (`main`, `#C0461C` / `#EE7C4B`), **herb** (`side`, `#3E7B35` / `#82BC63`), **beet** (`dessert`, `#A23B6B` / `#E07AA6`): a pan's fill bar, a category's square mark, the strip beside a dish on the ticket. `shared/ui/food.ts` matches a category by name; any other category is steel.

### Tertiary: state
- **Danger** (`#B42318` / `#FF9585`), **ok** (`#17694F` / `#6FD4B4`), **closed** (`#3D4A63` / `#AEBBD3`), **sold out** (`#4A535D` / `#AAB1B9`), each with a `-soft` ground: errors, success and *Active*, a closed day, a sold-out dish. Each `DEFAULT` is readable text on its own soft ground and on `surface`.

### Neutral: steel
- **Steel counter** (`canvas`, `#E4E8EC` / `#121518`): the page.
- **Steel pan** (`surface`, `#F7F8F9` / `#1C2025`): a raised pan, panel, card or control.
- **Steel well** (`sunken`, `#D9DEE3` / `#0C0E10`): what is pressed in: a fill track, the pickup stub, a hover, a disabled control.
- **Hairline rim** (`rim`, `#B4BCC5` / `#353C44`): separators and the edge of a pan or panel.
- **Control rim** (`rim-strong`, `#69737E` / `#7F8994`): the border of anything you can press or type in (3:1).
- **Graphite text** (`fg`, `#1B2026` / `#EEECE7`) and **muted text** (`fg-muted`, `#4A535D` / `#AAB1B9`).

### Charts (D51)
- **Chart steel blue** (`chart-1`, `#1E3F66` / `#A9CBF0`; `chart-2`, `#5A86B6` / `#4A78AA`): two steps of one muted steel blue for plain series, the strong step first (in dark the light step is the strong one). They are told apart by lightness (colour-blind ΔE about 24 in both themes, checked with the `dataviz` skill's validator), by the legend and by their labels, never by hue: the food colours are the only saturated ones, so a chart never borrows them for a series that is not food. Both are at 3:1 or more on `surface`, where charts sit.
- **Chart grid** (`chart-grid`, `#D3D9DF` / `#2C3238`): the grid's hairlines and the track behind a column (a window's capacity); recessive on purpose, so it carries no data and has no contrast pair.
- A neutral reference series (the baseline) is `rim-strong`, drawn dashed.
- **Categorical** (`chart-cat-1` to `chart-cat-8`, D54; light `#1E3F66 #D0661A #0B8276 #7A4FC9 #C13A6A #8C7A00 #3A8FD0 #3D8A2A`, dark `#A9CBF0 #E8823A #26B39C #A58BF2 #F0779F #CFAE2E #3F7FCF #78C25E`): eight hues for the parts of a whole that are not states, a dish's share in a donut, always in this order and each part by its place in the list, never by its rank. Neighbours, the eighth beside the first included, are checked with the `dataviz` validator (colour-blind ΔE 9.4 light, 12.6 dark; normal vision 19.8 and 16.8), so a donut keeps its parts in the page's order, never sorted by size, which would put any two side by side. Each is at 3:1 or more on `surface`. The first is `chart-1`; the validator's lightness and chroma checks fail on that steel by design, as on every chart token.
- **QR code** (`qr-ink` `#1B2026` on `qr-paper` `#FFFFFF`, the same in both themes, D64): only the ticket's QR code. A camera and `jsQR` read dark modules on a light ground best, so the code keeps them in the dark theme too, a white tile on the steel-black ticket.

### Named rules
- **Food means food.** The four food colours are the only saturated colours and appear only where a dish or its category is shown. A state is never shown in a food colour, and a food colour never shows a state.
- **One strong fill per decision.** `action` marks the primary action or the chosen option; nothing else uses it.
- **Flags are pictures, not colours (D57).** The language switch's three flags (`src/flags/*.svg`, 18 × 12 px, `rounded-sm`, a `rim` ring so white and red never melt into the panel) keep their own colours in both themes; they are the only colours that are not tokens, and nothing else may borrow them.

## Typography

Two faces, bundled from `@fontsource-variable` (OFL, no CDN), both with tabular figures and the Romanian letters ș ț ă î â:

- **Archivo**, set semi-condensed (`font-display`: `font-stretch: 87.5%`, tabular numbers): headings and **every number** (prices, counts, times, the order number), like the stamped plate on a steel counter. A price is the number in the language's format, a no-break space, then *RON* (`12,50 RON` in Romanian and French, `12.50 RON` in English, the `ron` pipe); never the currency pipe, which moves the unit by language.
- **Public Sans**: everything else. The whole page uses tabular numbers (`font-variant-numeric: tabular-nums` on `:root`).

### Hierarchy
- **Display** (Archivo 700, 2.25rem, 3rem from 768 px, line-height 1): the page's `h1`; the chosen pickup time on the ticket and the stub (3.75rem; 4.5rem on the stub from 768 px).
- **Headline** (Archivo 700, 1.5rem): section headings (`Portions per dish`, `Pickup windows`, `Add a dish`).
- **Title** (Archivo 700, 1.125rem): a dish's name in a pan, a day in the week page.
- **Body** (Public Sans 400, 1rem, line-height 1.5; 0.875rem for secondary text): intros are held to `max-w-prose`.
- **Label** (Public Sans 600, 0.875rem): field labels, buttons, chips.

### Named rules
- **Sentence case.** No all-caps labels, no eyebrows above headings, no `→`, no `·` meta strings.
- **Headings balance, paragraphs are pretty** (`text-wrap: balance` / `pretty`).

## Layout

- **Phones first, from 360 px.** Tailwind's breakpoints: `sm` 640, `md` 768, `lg` 1024, `xl` 1280.
- **Student shell:** a sticky top bar (the mark, today and the cutoff countdown); below 768 px a bottom bar of four (Menu, Week, Ticket, Me); from 768 px the same places plus My orders in the top bar. On the menu page the ticket is a side panel from 1024 px; below, a ticket bar above the bottom bar opens the `/ticket` page, where the same place holds the chosen window, the total and *Place pre-order* (the ticket's foot, pinned below 1024 px, so the primary action stays in thumb reach however many windows the list holds).
- **Staff shell:** a side rail from 1024 px (the role's pages, then the account, *Sign out*, the theme and *Hide menu* at its foot); *Hide menu* folds it to a 56 px strip of the pages' icons with *Show menu* at its top, and the page gets the width; remembered on the device. Narrower, a top bar whose *Menu* button slides the rail in over the page.
- **Pages** start with an `h1` and one short intro, then their panels. Pans sit in a grid by category (one column on a phone, more as the width allows); the pickup windows are one strict column, like a timetable. Tables appear only from 1024 px (1280 px for the staff accounts); below that each row is a card. D51 replaces those cards with tables (*Data* below), page by page in Sprint 6 item 9; until a page is rebuilt, this sentence describes it. The counter (C2) groups orders under their pickup window's time as a headline; a window that has ended folds into one row on a panel (a `details` whose summary says what it still has to collect, with a chevron that turns when open), so what is still to hand out stays on top.
- **Never covered:** `scroll-padding` keeps the sticky and fixed bars off what is focused or scrolled to.

## Elevation & Depth

Flat steel with one lift. Panels and pans are separated by a hairline rim and a step in tone (counter, pan, well), not by shadow.

### Shadow vocabulary
- **Lift** (`shadow-lift`; light `0 1px 2px rgb(27 32 38 / .08), 0 8px 24px -8px rgb(27 32 38 / .18)`, dark `0 1px 2px rgb(0 0 0 / .5), 0 12px 32px -8px rgb(0 0 0 / .6)`): only what floats over the counter: the ticket, an open rail or menu, a dialog.

## Shapes

Tight radii, as on a gastronorm pan: 4 px (`rounded`) for pans, chips, controls, window slots, KPI tiles and a table's frame; 8 px (`rounded-lg`) only for panels and the ticket; 2 px (`rounded-sm`) for marks, fill bars and legend keys. Tailwind's radii are replaced, so a soft round card cannot creep in.

**Not every corner is rounded** (M1, 30 Nov 2026). A radius is chosen per corner, and the default is the smallest that reads:

- **Square** where an edge meets something: a bar or column at its baseline, the parts of a stacked bar (each other and the bar's ends, so the bar reads as one whole and no part as a pill), table cells, a sticky column's edge, a header's rule, a strip that runs to its container's edge.
- **2 px** on the free end of a mark (a bar's tip, a column's cap, a capacity track's top) and on small keys and marks: a touch off square, never a pill.
- **4 px** on what a person presses or reads as one thing (controls, pans, KPI tiles, a table's frame, the tooltip); **8 px** only on panels and the ticket, the few things that sit on the counter on their own.
- Never a radius bigger than the thing's own corner calls for, and never `rounded-full` except a dot. The ticket has a perforation: a dashed rule with a half-circle notch cut into each edge, and the stub on My orders is set off by a dashed rim.

## Components

All in `frontend/src/app/shared/ui/`; every interactive one is at least 44 px tall (`min-h-tap`) and keeps its native element.

### Buttons
- **Shape:** 4 px radius, 44 px tall, 16 px side padding, Public Sans 600 at 0.875rem; `size="lg"` is 56 px with the display face.
- **Primary:** `action` fill, `on-action` text; hover lightens the fill to 85 %.
- **Secondary:** steel pan with the control rim; hover sinks to the well. **Quiet:** no rim until hovered. **Danger:** danger text and rim on steel; hover tints danger-soft.
- **Disabled:** the well, muted text, a hairline rim, `not-allowed` cursor.

### Chips
- `button[ccChip]` with `aria-pressed`: steel with the control rim; pressed is the `action` fill. An optional food square before the text (`tone`). Used for the menu's days, the role switch, the theme switch and a dish's allergens in Dishes.

### Inputs / Fields
- `cc-field` wraps `input[ccInput]`: the label above (0.875rem, 600), the input 44 px on steel with the control rim, the hint or the error below, joined with `aria-describedby`; an error turns the rim and its text `danger` and sets `aria-invalid`. Hover darkens the rim to the text colour.
- **A secret** (every password and the administrator's code, Sprint 6 item 10) is `input[ccInput][ccSecret]` with a reveal button (`button[ccReveal]`) in the field: a quiet 44 px square inside the input's right edge, the eye icon (an eye struck through while the text shows), `text-fg-muted` turning `text-fg` on hover, no fill and no rim of its own; the input keeps `pr-12` so text never runs under it. The button sits beside the label, not inside it, so the field's name stays the label alone; its own name says what it does (*Show password* / *Hide password*, *Show code* / *Hide code*) and `aria-pressed` whether the text shows. A pointer press leaves the focus and the caret in the input. Sending the form hides it again. A field that must match another (*Confirm password*) shows the mismatch as its own error, on submit, never while typing.

### Navigation
- **Student:** top links and the bottom bar; the current place is a steel-well tab with `aria-current="page"`; the Ticket item carries the cart's count.
- **Staff rail:** each page a 44 px row with its icon; the current page is the `action` fill, and only the other rows react to hover. Folded to the strip, each row is a 44 px icon whose name shows beside it on hover and keyboard focus in a small `surface` panel with the `rim-strong` hairline and the lift (never `title`); the link's own text stays its name for screen readers.

### The pan (signature)
`cc-pan`: a rectangular steel pan with a header strip (the category's food square and its name), the dish's name and price, a `meter` of the portions left out of those cooked filled in the food colour, then "N left" and "of M". At 20 % or less it says "Only N left"; at zero the track is **hatched** and it says "Sold out". Every state reads without colour. The fill eases in from empty when the pan arrives and to its new level when the portions change (`reveal`, UI5). Under the price, the dish's description in `fg-muted` (one line when longer than about a line, `DESCRIPTION_PREVIEW`, with a quiet underlined *More* / *Less* of 44 px, `aria-expanded`, its hidden words naming the dish) and its allergens (see *Allergens*).

### Allergens
D49, AL2. **Words, never icons alone:** a dish's allergens read "Allergens: Gluten, Milk" (the label `font-semibold`, the names in the EU list's order, as the API returns them). None entered reads **No allergens listed** in `fg-muted`, never "None" or "Allergen-free": it means the canteen entered none, not that the dish has none. No colour marks an allergen: `danger` is for errors and food colours are for food. The student's menu shows **one note** above the serving line, on a `sunken` ground with the hairline rim (a note, not a state): *Allergens are entered by the canteen. If you have an allergy, check at the counter.* Beside search, a disclosure (*Hide dishes with…*, showing the chosen count in a 2 px `action` badge when closed) opens a steel panel with a `fieldset` of the 14 allergens as real checkboxes styled as chips (`action` fill and checkmark when chosen, 4 px corners, wrapping at 360 px); dishes with no allergens listed stay shown, a status line counts the hidden dishes with *Show all*, and an empty state offers *Show all* when every dish is hidden. In Dishes the manager picks them as **toggle chips** (`button[ccChip]`, `aria-pressed`, the pressed `action` fill) in a `fieldset` named *Allergens*, all 14 in the list's order, with a line saying what none pressed means; the table lists them in words in an *Allergens* column.

### The menu's hero band
`cc-menu-hero` (UI5): the student menu opens on one panel with the day's `h1` and the one-line intro, then two cells under a hairline. **Where the day stands:** for today a ring (an 80 px SVG circle, the track in the well, the arc in `action`, the cutoff time inside) that drains toward the cutoff, showing the share of the day before the cutoff still left (from the API's clock), with "Orders close / in 1 h 5 min / at 10:00 today" beside it; a later day says the cutoff on that day, without a ring; a closed day turns the cell `closed-soft` with the empty ring and what the student can still do. A screen reader hears one sentence (the deadline), never the ring. **What is left:** the portions left across the menu (counting up as the day arrives) "of N portions left on this menu", one 12 px bar split by category in the food colours (square joins, a 2 px gap in the panel colour), each category's number in words below it, and how many dishes are sold out in `soldout`. The ring and the bar grow in once the menu has loaded.

### The window slot
`button[ccWindowSlot]`: a pickup window in the timetable column: start in bold, "to" end, one 2–4 px mark per place (filled when booked, on one row at every width), then "N left" or "Full". Chosen is the `action` fill with `aria-pressed`; a full window is disabled.

### Dialogs
`cc-dialog` (PW3): the browser's `<dialog>` opened as modal, so the focus stays in it, the page behind is inert and Escape closes it. A `surface` panel, `rounded-lg`, the `rim` hairline and the lift, at most 28 rem wide (the viewport less 2 rem on a phone), over a `fg` backdrop at 40 %; its heading names it, *Close* (an icon, 44 px) at its top right, and it arrives with `animate-reveal` (none under reduced motion). Only for a short form about one thing the page already shows (change your password, reset a person's password) or a tool that works on it (the counter's scanner, D64); never for a message or a confirmation that a second click can do.

`cc-qr-code` (D64): a QR code drawn as one SVG path of `qr-ink` modules on a `qr-paper` square with a four-module margin and `rounded` corners, crisp at any size. On the ticket it sits below the dishes, 9 rem wide on a phone and 10 rem from `md`, with *Show this code at the counter: staff scan it to find your order.* beside it; only while the order waits to be picked up. At the counter, the row a scan found sits on `sunken` with a 2 px line in the `action` colour inside its edges, until the next scan; a status label on it that is normally on `sunken` (*To collect*, *No-show*) takes `surface` there, so it still reads as a label.

### The ticket
`cc-cart-panel`: the cart as a ticket on a lifted panel: the day ("Lunch today, Tue 24 Nov"), the cutoff line, the dishes with a food strip and a − / + stepper, the perforation, the pickup windows, the chosen time large, the total and *Place pre-order*. The order page is the ticket's stub; straight after an order is placed (`?placed=1`) or changed (`?changed=1`) it **prints**: it slides down out of the counter's slot as its clip opens (`animate-print`, the count duration), once; opened from My orders it simply stands there.

### Tables (D51)
`cc-table-frame` around a `table[ccTable]`: the toolbar (`[ccTableToolbar]`: a filter, *Export CSV*) above a 4 px frame that scrolls sideways and is a named region a keyboard can scroll. The header is the muted label face on steel with a control-rim rule below, sticky inside the frame (a long table gives the frame `maxHeight`); rows are parted by hairlines, numbers right-aligned in the display face (`td.cc-num`); `stickyFirst` keeps the first column in view with a hairline at its edge. A sortable header is `button[ccSortHeader]` in a `th` with `aria-sort`: the header's words and a chevron that shows only once the column is sorted.

An **expanded row** holds a row's editor (a published menu's, a dish's): one cell spanning every column (`td.cc-expanded`) on the sunken steel, under the row it edits, which keeps its numbers in view. Its form (`.cc-expanded-body`) is exactly as wide as the frame and sticks to the frame's left edge, so on a phone it fits the screen while the table beside it scrolls (the frame is a size container; `cqw`). The *Edit* that opens it says so with `aria-expanded` and closes it again.

### Charts (D51)
`cc-chart` draws a spec from the option builders in `shared/ui/charts/` as SVG. Marks: bars and columns at most 24 px with a 2 px rounded free end, square at the baseline; a stacked bar square throughout; lines 2 px with 8 px dots ringed in the panel colour; a 2 px gap in the panel colour between stacked parts; the range as a whisker with caps in the text colour, or as a 12 % wash of `chart-1`. Text: dish names and dates in the body face, every value and tick in the display face, all in text colours; a value at a bar's tip or on a column's cap, at a column's foot when whiskers are drawn over it. A legend only for two series or more, in HTML above the plot (not ECharts'): it wraps like text on a phone and pushes the plot down, and each key is drawn as its series is (a 12 px square with 2 px corners for bars, a line or a dashed line, a band, a whisker), so identity never rests on colour alone. The tooltip has 4 px corners. The tooltip is a steel panel with a control rim. Beside horizontal bars a long name breaks onto a second line.

**Pies and donuts (D54)**, only for the parts of one whole and at most 8: from 12 o'clock, clockwise, the parts in the order given; a 2 px gap in the panel colour between slices, square-edged; each slice's share outside it in the display face on a short leader line (short enough for a phone: a name there was cut to "…" at 360 px), and the legend naming each part with its value and share ("Picked up 88 (58 %)"); a zero part not drawn, but kept in the legend and the words; the donut's hole holds the total in the display face and what it counts in muted text. Other D54 forms: bars side by side (each part from the baseline), 100 % bars (each thing its own whole), a window's fill (booked as a share of a full-height track, *Full* in words) and columns above and below zero (the difference, a minus sign below). Switching a chart's form morphs its marks into the new form's (ECharts' universal transition), off under reduced motion; `cc-chart` takes a new form's height before drawing it, or the resize would cut the morph. A pie's shares, their leader lines and the donut's total never stand beside an empty ring: they come in once its slices are whole (ECharts' `finished`, not a set time: a switch from bars ran past 400 ms) and fade in over 200 ms; a pie redrawn as a pie (Today's refresh every minute) keeps them in view.

### Show as (D54)
`cc-chart-choice`, in a chart's header: *Show as* and a segmented control (one 4 px-cornered frame with a control rim, square segments inside), a `radiogroup` of buttons, each a drawn icon of its form and its name, 44 px tall; the chosen one in the action fill. Where its heading row is narrower than 30 rem (a phone, or a narrow card such as Today's pickup windows at 1440 px) only the chosen one keeps its name in view (the others' stay for screen readers and as a tip), so four forms fit in 360 px; the row is a size container, so the card's width decides, not the viewport's (the French names ran out of that card in L4). *Show as* goes above the buttons when both do not fit on one line. Arrow keys, Home and End choose, and only the chosen one is in the tab order. Not shown for a chart with one form. The choice is remembered per browser, per chart (`ChartChoiceStore`).

### The KPI tile
`cc-kpi`: a figure, not a record, on a tile with 4 px corners: the label in the muted label face, the number in the display face at 2.25rem (counting up as it arrives), "of N" muted beside it, a change signed in words ("+3 since the last refresh"), `ok` or `danger` only by whether that direction is good, and a sparkline (a muted 2 px line, its last point in `chart-1`). On a live page (`pulse`, Today) a number that changes after it first showed **pulses once**: a ring in the `action` colour widens from the tile and fades (`animate-pulse-once`), while the number counts to its new value.

### Export CSV
`cc-export-csv`: a secondary button with the download icon, disabled while the table is empty, and an optional note before it in muted text when the file holds something to know (student names).

## Data

The rules of D51 (README §15, `docs/adr/051-tables-charts-and-motion.md`), from the teacher's feedback of 30 Nov 2026 (too many cards, records as tables, statistics as charts). The components that carry them are under *Components* (step UI1); the pages move onto them in the steps after.

### When a card, a table or a chart
- **A card (a pan, a panel) is a thing a person picks or holds:** a dish on the student's menu, the ticket, the order's stub. Nothing else is a card.
- **A table is a list of records** (orders, menus, dishes, accounts, a report's rows, a forecast per dish), at every width.
- **A chart is a statistic** (portions, bookings, a status split, a forecast, a trend), and never alone: its numbers are also in text, in a table beside it or a summary sentence.

### Tables
- A semantic `<table>` named by its caption or heading; a sticky header; numbers right-aligned in the display face; hairlines between rows, no zebra stripes; actions in the last column, as buttons of their own.
- Sortable headers only where a person sorts (Reports' dishes), with `aria-sort`; other tables keep one fixed order (Dishes: active first, then by name).
- Below `md` a wide table scrolls sideways inside its own frame with the first column sticky; every list does so since UI4, short ones too (My orders, Staff accounts: compact two-line rows were planned, but one table at every width keeps one markup and reads the same). Never cards.
- A toolbar above holds the table's filter and *Export CSV*.

### Charts
- Apache ECharts, drawn as **SVG**, only through `cc-chart` and the typed option builders in `shared/ui/charts/`; no component sets ECharts options of its own.
- **Anatomy:** a title in words that says what is counted, the value axis from zero, the fewest grid lines that read (hairline `rim`), labels in the body face and numbers in the display face, a tooltip with the exact numbers, a legend only for two series or more. A horizontal bar for named things (dishes), a column for time slots and days, a stacked bar for a split, a line for a trend over days, the range as whiskers or a band.
- **Colours from tokens, through the runtime theme** (rebuilt when the theme switches): steel and `action` for plain series; a food colour only when the series is a food category; a state colour only for a state (picked up `ok`, no-show `danger`, sold out `soldout`). A sold-out dish is also said in words. New chart tokens get both themes and a contrast pair.
- **Accessible:** ECharts' `aria` description on; the same numbers as text, which is what the end-to-end tests read.

### Motion with meaning
Motion shows that something real changed or arrived, never decoration: a pan's fill eases to its new level, a dashboard's numbers count up when it opens, a chart grows in on first view, the ticket prints when an order is placed or changed, the cutoff countdown drains as a ring, a number that changed on a live page pulses once, the staff rail folds and unfolds (texts fade before the column narrows and after it widens, so nothing wraps on the way), the staff drawer slides in from the left over a fading backdrop. The live pages (Today, the Counter) refresh themselves while open, never during an action.

### Exports
*Export CSV* in a table's toolbar, for staff and the administrator only, never on a student's page; UTF-8 with a BOM, RFC 4180, a header row in words, dates `yyyy-MM-dd`, a file name `campuscanteen-<what>-<date or range>.csv`, or `campuscanteen-<what>.csv` for a list that is not a day's (dishes, staff accounts). An export that holds student names (the Counter's) says so beside its button.

## Do's and Don'ts

### Do:
- **Do** take every colour from a token; add a token (with both themes and a contrast pair in `styles.contrast.spec.ts`) before using a new colour.
- **Do** put every number in the display face, with tabular figures.
- **Do** show a state in words as well as colour (sold out is hatched and says so; a full window says *Full*).
- **Do** keep controls at 44 px or more and the 2 px focus ring in the text colour, offset 2 px.
- **Do** label SYNTHETIC data as SYNTHETIC.
- **Do** keep motion to the tokens, on the one ease-out curve: `duration-quick` (120 ms) and `duration-base` (200 ms) for controls; from D51, `reveal` (about 400 ms) for what arrives (a chart growing in, the ticket printing, a pan's fill) and `count` for a number counting up and for the ticket printing (UI5: 400 ms read as a flicker for something the size of the ticket). Script-driven motion goes through `shared/ui/motion.ts`: `counted()` for a number, `arrived()` for what grows in from empty (it waits until its content exists, so a band that loads its data later still grows in). Reduced motion turns all of it off: the page cross-fade, the count-up (the final number shows at once) and ECharts' own animation too.
- **Do** give every chart its numbers in text as well.
- **Do** show a list of records as a table, at every width (*Data*).

### Don't:
- **Don't** use a food colour for a state, or a state colour for food.
- **Don't** use a hard offset shadow, a radius above 8 px, gradient text, glass, or a coloured bar down one side of a box.
- **Don't** put an eyebrow above a heading, set labels in capitals, or use emoji or Unicode arrows as icons (the icons are drawn SVG, `cc-icon`).
- **Don't** read the browser's clock: today, the cutoff and the countdown come from the API (D31).
- **Don't** make a card of a record: a card is a thing a person picks or holds (*Data*).
- **Don't** animate for decoration, loop an animation, or delay an action behind one.
- **Don't** write a colour or an ECharts option in a page: charts go through `cc-chart` and the option builders.
- **Don't** put an export on a student's page.
- **Don't** let a hover state repaint the current or chosen item (the staff rail's current page lost its text to hover before A5).
