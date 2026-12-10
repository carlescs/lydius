/** One choice of a toolbar's sort or group-by control. */
export interface ToolbarOption {
  readonly value: string;
  readonly label: string;
}

/** A filter that is set, shown as a removable chip. `key` tells the page which filter to clear. */
export interface ActiveFilter {
  readonly key: string;
  readonly label: string;
}
