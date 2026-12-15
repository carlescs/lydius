/** From this many groups on, groups start collapsed (ADR 0058). */
export const COLLAPSE_FROM_GROUPS = 6;
/** When groups start collapsed, this many of those with new findings start open all the same. */
export const AUTO_OPEN_NEW_GROUPS = 2;
/** A group opens with this many findings; "Show more" adds this many again. */
export const GROUP_ROWS_STEP = 50;
/** The most findings of one group the list loads; narrow the filter to see the rest. */
export const GROUP_ROWS_MAX = 200;
