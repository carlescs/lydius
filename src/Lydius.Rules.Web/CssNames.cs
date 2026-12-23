using System.Collections.Frozen;

namespace Lydius.Rules.Web;

/// <summary>
/// The names CSS has, in lower case and without vendor prefixes: from the MDN browser data and the drafts, and the
/// at-rules that Tailwind CSS, PostCSS and Sass add. Update them when a rule reports a new CSS feature.
/// </summary>
internal static class CssNames
{
    /// <summary>Properties.</summary>
    public static readonly FrozenSet<string> Properties = Split("""
        accelerator accent-color additive-symbols align-content align-items align-self align-tracks alignment-baseline
        all alt anchor-name anchor-scope animation animation-composition animation-delay animation-direction
        animation-duration animation-fill-mode animation-iteration-count animation-name animation-play-state
        animation-range animation-range-end animation-range-start animation-timeline animation-timing-function
        animation-trigger animation-trigger-behavior animation-trigger-exit-range animation-trigger-exit-range-end
        animation-trigger-exit-range-start animation-trigger-range animation-trigger-range-end
        animation-trigger-range-start animation-trigger-timeline app-region appearance ascent-override aspect-ratio
        audio-level azimuth backdrop-filter backface-visibility background background-attachment background-blend-mode
        background-clip background-color background-image background-origin background-position background-position-x
        background-position-y background-repeat background-repeat-x background-repeat-y background-size base-palette
        baseline-shift baseline-source behavior block-ellipsis block-size block-step block-step-align block-step-insert
        block-step-round block-step-size bookmark-label bookmark-level bookmark-state border border-block
        border-block-color border-block-end border-block-end-color border-block-end-style border-block-end-width
        border-block-start border-block-start-color border-block-start-style border-block-start-width border-block-style
        border-block-width border-bottom border-bottom-color border-bottom-left-radius border-bottom-right-radius
        border-bottom-style border-bottom-width border-boundary border-collapse border-color border-end-end-radius
        border-end-start-radius border-image border-image-outset border-image-repeat border-image-slice
        border-image-source border-image-width border-inline border-inline-color border-inline-end
        border-inline-end-color border-inline-end-style border-inline-end-width border-inline-start
        border-inline-start-color border-inline-start-style border-inline-start-width border-inline-style
        border-inline-width border-left border-left-color border-left-style border-left-width border-radius border-right
        border-right-color border-right-style border-right-width border-shape border-spacing border-start-end-radius
        border-start-start-radius border-style border-top border-top-color border-top-left-radius
        border-top-right-radius border-top-style border-top-width border-width bottom box-align box-decoration-break
        box-direction box-flex box-flex-group box-lines box-ordinal-group box-orient box-pack box-shadow box-sizing
        box-snap break-after break-before break-inside buffered-rendering caption-side caret caret-animation caret-color
        caret-shape chains clear clip clip-path clip-rule color color-adjust color-interpolation
        color-interpolation-filters color-profile color-rendering color-scheme column-count column-fill column-gap
        column-height column-progression column-rule column-rule-break column-rule-color column-rule-outset
        column-rule-style column-rule-width column-span column-width column-wrap columns contain
        contain-intrinsic-block-size contain-intrinsic-height contain-intrinsic-inline-size contain-intrinsic-size
        contain-intrinsic-width container container-name container-type content content-visibility continue
        corner-block-end-shape corner-block-start-shape corner-bottom-left-shape corner-bottom-right-shape
        corner-bottom-shape corner-end-end-shape corner-end-start-shape corner-inline-end-shape
        corner-inline-start-shape corner-left-shape corner-right-shape corner-shape corner-start-end-shape
        corner-start-start-shape corner-top-left-shape corner-top-right-shape corner-top-shape counter-increment
        counter-reset counter-set cue cue-after cue-before cursor cx cy d descent-override direction display
        display-align dominant-baseline dynamic-range-limit elevation empty-cells enable-background epub-caption-side
        epub-hyphens epub-text-combine epub-text-emphasis epub-text-emphasis-color epub-text-emphasis-style
        epub-text-orientation epub-text-transform epub-word-break epub-writing-mode fallback field-sizing fill
        fill-break fill-color fill-image fill-opacity fill-origin fill-position fill-repeat fill-rule fill-size filter
        flex flex-basis flex-direction flex-flow flex-grow flex-line-count flex-shrink flex-wrap float float-defer
        float-offset float-reference flood-color flood-opacity flow flow-from flow-into font font-display font-family
        font-feature-settings font-kerning font-language-override font-optical-sizing font-palette font-size
        font-size-adjust font-smooth font-stretch font-style font-synthesis font-synthesis-position
        font-synthesis-small-caps font-synthesis-style font-synthesis-weight font-variant font-variant-alternates
        font-variant-caps font-variant-east-asian font-variant-emoji font-variant-ligatures font-variant-numeric
        font-variant-position font-variation-settings font-weight font-width footnote-display footnote-policy
        forced-color-adjust frame-sizing gap glyph-orientation-horizontal glyph-orientation-vertical grid grid-area
        grid-auto-columns grid-auto-flow grid-auto-rows grid-column grid-column-end grid-column-gap grid-column-start
        grid-gap grid-row grid-row-end grid-row-gap grid-row-start grid-template grid-template-areas
        grid-template-columns grid-template-rows hanging-punctuation height hyphenate-character hyphenate-limit-chars
        hyphenate-limit-last hyphenate-limit-lines hyphenate-limit-zone hyphens image-orientation image-rendering
        image-resolution ime-mode inherits initial-letter initial-letter-align initial-letter-wrap initial-value
        inline-size inline-sizing input-format input-security inset inset-area inset-block inset-block-end
        inset-block-start inset-inline inset-inline-end inset-inline-start interactivity interest-delay
        interest-delay-end interest-delay-start interpolate-size isolation item-cross item-direction item-flow item-pack
        item-slack item-track item-wrap justify-content justify-items justify-self justify-tracks kerning layout-flow
        layout-grid layout-grid-char layout-grid-line layout-grid-mode layout-grid-type left letter-spacing
        lighting-color line-break line-clamp line-fit-edge line-gap-override line-grid line-height line-height-step
        line-increment line-padding line-snap link-parameters list-style list-style-image list-style-position
        list-style-type margin margin-block margin-block-end margin-block-start margin-bottom margin-break margin-inline
        margin-inline-end margin-inline-start margin-left margin-right margin-top margin-trim marker marker-end
        marker-knockout-left marker-knockout-right marker-mid marker-offset marker-pattern marker-segment marker-side
        marker-start marks mask mask-border mask-border-mode mask-border-outset mask-border-repeat mask-border-slice
        mask-border-source mask-border-width mask-clip mask-composite mask-image mask-mode mask-origin mask-position
        mask-position-x mask-position-y mask-repeat mask-size mask-source-type mask-type masonry-auto-flow math-depth
        math-shift math-style max-block-size max-height max-inline-size max-lines max-width max-zoom min-block-size
        min-height min-inline-size min-intrinsic-sizing min-width min-zoom mix-blend-mode motion motion-offset
        motion-path motion-rotation nav-down nav-index nav-left nav-right nav-up navigation negative object-fit
        object-position object-view-box offset offset-anchor offset-block-end offset-block-start offset-distance
        offset-inline-end offset-inline-start offset-path offset-position offset-rotate offset-rotation opacity order
        orientation orphans outline outline-color outline-offset outline-style outline-width overflow overflow-anchor
        overflow-block overflow-clip-box overflow-clip-margin overflow-clip-margin-block overflow-clip-margin-block-end
        overflow-clip-margin-block-start overflow-clip-margin-bottom overflow-clip-margin-inline
        overflow-clip-margin-inline-end overflow-clip-margin-inline-start overflow-clip-margin-left
        overflow-clip-margin-right overflow-clip-margin-top overflow-inline overflow-wrap overflow-x overflow-y overlay
        override-colors overscroll-behavior overscroll-behavior-block overscroll-behavior-inline overscroll-behavior-x
        overscroll-behavior-y pad padding padding-block padding-block-end padding-block-start padding-bottom
        padding-inline padding-inline-end padding-inline-start padding-left padding-right padding-top page
        page-break-after page-break-before page-break-inside page-orientation paint-order path-length pause pause-after
        pause-before pen-action perspective perspective-origin perspective-origin-x perspective-origin-y pitch
        pitch-range place-content place-items place-self play-during pointer-events position position-anchor
        position-area position-try position-try-fallbacks position-try-options position-try-order position-visibility
        prefix print-color-adjust property-name quotes r range reading-flow reading-order region-fragment resize rest
        rest-after rest-before richness right rotate row-gap row-rule row-rule-break row-rule-color row-rule-outset
        row-rule-style row-rule-width ruby-align ruby-merge ruby-overhang ruby-position rule rule-break rule-color
        rule-outset rule-paint-order rule-style rule-width running rx ry scale scroll-axis-lock scroll-behavior
        scroll-initial-target scroll-margin scroll-margin-block scroll-margin-block-end scroll-margin-block-start
        scroll-margin-bottom scroll-margin-inline scroll-margin-inline-end scroll-margin-inline-start scroll-margin-left
        scroll-margin-right scroll-margin-top scroll-marker-group scroll-padding scroll-padding-block
        scroll-padding-block-end scroll-padding-block-start scroll-padding-bottom scroll-padding-inline
        scroll-padding-inline-end scroll-padding-inline-start scroll-padding-left scroll-padding-right
        scroll-padding-top scroll-snap-align scroll-snap-coordinate scroll-snap-destination scroll-snap-margin
        scroll-snap-margin-bottom scroll-snap-margin-left scroll-snap-margin-right scroll-snap-margin-top
        scroll-snap-points-x scroll-snap-points-y scroll-snap-stop scroll-snap-type scroll-snap-type-x
        scroll-snap-type-y scroll-start-target scroll-target-group scroll-timeline scroll-timeline-axis
        scroll-timeline-name scrollbar-arrow-color scrollbar-base-color scrollbar-color scrollbar-dark-shadow-color
        scrollbar-darkshadow-color scrollbar-face-color scrollbar-gutter scrollbar-highlight-color
        scrollbar-shadow-color scrollbar-track-color scrollbar-width shape-image-threshold shape-inside shape-margin
        shape-outside shape-rendering size size-adjust slider-orientation snap-height solid-color solid-opacity
        spatial-navigation-action spatial-navigation-contain spatial-navigation-function speak speak-as speak-header
        speak-numeral speak-punctuation speech-rate src stop-color stop-opacity stress string-set stroke stroke-align
        stroke-alignment stroke-break stroke-color stroke-dash-corner stroke-dash-justify stroke-dashadjust
        stroke-dasharray stroke-dashcorner stroke-dashoffset stroke-image stroke-linecap stroke-linejoin
        stroke-miterlimit stroke-opacity stroke-origin stroke-position stroke-repeat stroke-size stroke-width suffix
        supported-color-schemes symbols syntax system tab-size table-layout text-align text-align-all text-align-last
        text-anchor text-autospace text-autospace-size text-box text-box-edge text-box-trim text-combine-upright
        text-decoration text-decoration-blink text-decoration-color text-decoration-inset text-decoration-line
        text-decoration-line-through text-decoration-none text-decoration-overline text-decoration-skip
        text-decoration-skip-box text-decoration-skip-ink text-decoration-skip-inset text-decoration-skip-self
        text-decoration-skip-spaces text-decoration-style text-decoration-thickness text-decoration-trim
        text-decoration-underline text-emphasis text-emphasis-color text-emphasis-position text-emphasis-skip
        text-emphasis-style text-fit text-group-align text-indent text-justify text-justify-trim text-kashida
        text-kashida-space text-line-through text-line-through-color text-line-through-mode text-line-through-style
        text-line-through-width text-orientation text-overflow text-overline text-overline-color text-overline-mode
        text-overline-style text-overline-width text-rendering text-shadow text-size-adjust text-spacing
        text-spacing-trim text-transform text-underline text-underline-color text-underline-mode text-underline-offset
        text-underline-position text-underline-style text-underline-width text-wrap text-wrap-mode text-wrap-style
        timeline-scope timeline-trigger timeline-trigger-activation-range timeline-trigger-activation-range-end
        timeline-trigger-activation-range-start timeline-trigger-active-range timeline-trigger-active-range-end
        timeline-trigger-active-range-start timeline-trigger-name timeline-trigger-source top touch-action
        touch-action-delay transform transform-box transform-origin transform-origin-x transform-origin-y
        transform-origin-z transform-style transition transition-behavior transition-delay transition-duration
        transition-property transition-timing-function translate trigger-scope types uc-alt-skin uc-skin unicode-bidi
        unicode-range user-select user-zoom vector-effect vertical-align view-timeline view-timeline-axis
        view-timeline-inset view-timeline-name view-transition-class view-transition-group view-transition-name
        view-transition-scope viewport-fill viewport-fill-opacity viewport-fit visibility voice-balance voice-duration
        voice-family voice-pitch voice-range voice-rate voice-stress voice-volume volume white-space
        white-space-collapse white-space-trim widows width will-change window-drag word-break word-space-transform
        word-spacing word-wrap wrap-after wrap-before wrap-flow wrap-inside wrap-through writing-mode x y z-index zoom
        """);

    /// <summary>Pseudo-classes, without the colon.</summary>
    public static readonly FrozenSet<string> PseudoClasses = Split("""
        active active-view-transition active-view-transition-type any any-link autofill blank buffering checked current
        default defined dir disabled empty enabled first first-child first-of-type focus focus-visible focus-within
        fullscreen future has has-slotted heading host host-context hover in-range indeterminate interest-source
        interest-target invalid is lang last-child last-of-type left link local-link matches modal muted not nth-child
        nth-last-child nth-last-of-type nth-of-type only-child only-of-type open optional out-of-range past paused
        picture-in-picture placeholder-shown playing popover-open read-only read-write required right root scope seeking
        stalled state target target-current target-within user-invalid user-valid valid visited volume-locked where
        xr-overlay
        """);

    /// <summary>Pseudo-elements, without the colons.</summary>
    public static readonly FrozenSet<string> PseudoElements = Split("""
        after backdrop before checkmark column content cue cue-region details-content file-selector-button first-letter
        first-line grammar-error highlight marker part picker picker-icon placeholder scroll-button scroll-marker
        scroll-marker-group search-text selection shadow slotted spelling-error target-text view-transition
        view-transition-group view-transition-image-pair view-transition-new view-transition-old
        """);

    /// <summary>At-rules, without the at sign.</summary>
    public static readonly FrozenSet<string> AtRules = Split("""
        annotation apply at-root bottom-center bottom-left bottom-left-corner bottom-right bottom-right-corner
        character-variant charset color-profile config container content contents counter-style custom-media
        custom-selector custom-variant debug define-mixin document each else env error extend font-face
        font-feature-values font-palette-values for forward function historical-forms host if import include keyframes
        layer left-bottom left-middle left-top macro media mixin namespace nest ornaments page plugin position-try
        property reference responsive result return right-bottom right-middle right-top scope screen slot source
        starting-style styleset stylistic supports swash tailwind theme top-center top-left top-left-corner top-right
        top-right-corner use utility value variant variants view-transition viewport warn while
        """);

    /// <summary>Functions that values, queries and at-rules have.</summary>
    public static readonly FrozenSet<string> Functions = Split("""
        abs acos alpha anchor anchor-size annotation asin atan atan2 attr blur brightness calc calc-size
        character-variant circle clamp color color-contrast color-mix color-stop conic-gradient container-progress
        content contrast contrast-color cos counter counters cross-fade cubic-bezier device-cmyk domain drop-shadow
        dynamic-range-limit-mix element ellipse env exp filter fit-content format from gradient grayscale hsl hsla
        hue-rotate hwb hypot ident if image image-rect image-set inherit inset invert lab layer lch leader light-dark
        linear linear-gradient local log matrix matrix3d max media media-document media-progress min minmax mod oklab
        oklch opacity ornaments paint palette-mix param path perspective polygon pow progress radial-gradient random
        random-item ray rect regexp rem repeat repeating-conic-gradient repeating-linear-gradient
        repeating-radial-gradient reversed rgb rgba rotate rotate3d rotatex rotatey rotatez round running saturate scale
        scale3d scalex scaley scalez scroll scroll-state selector sepia shape sibling-count sibling-index sign sin skew
        skewx skewy snap-block snap-inline sqrt src steps string style styleset stylistic superellipse supports swash
        symbols tan target-counter target-counters target-text tech to toggle translate translate3d translatex
        translatey translatez type url url-prefix var view xywh
        """);

    /// <summary>HTML, SVG and MathML elements, obsolete ones included.</summary>
    public static readonly FrozenSet<string> Elements = Split("""
        a abbr address area article aside audio b base bdi bdo blockquote body br button canvas caption cite code col
        colgroup data datalist dd del details dfn dialog div dl dt em embed fencedframe fieldset figcaption figure
        footer form geolocation h1 h2 h3 h4 h5 h6 head header hgroup hr html i iframe img input ins kbd label legend li
        link main map mark menu meta meter nav noscript object ol optgroup option output p param picture pre progress q
        rp rt ruby s samp script search section select selectedcontent slot small source span strong style sub summary
        sup table tbody td template textarea tfoot th thead time title tr track u ul var video wbr acronym applet
        basefont big blink center dir font frame frameset image keygen listing marquee nobr noembed noframes plaintext
        rb rtc strike tt xmp menuitem content shadow svg math animate animatemotion animatetransform circle clippath
        defs desc ellipse filter feblend fecolormatrix fecomponenttransfer fecomposite feconvolvematrix
        fediffuselighting fedisplacementmap fedistantlight fedropshadow feflood fefunca fefuncb fefuncg fefuncr
        fegaussianblur feimage femerge femergenode femorphology feoffset fepointlight fespecularlighting fespotlight
        fetile feturbulence foreignobject g hatch hatchpath line lineargradient marker mask metadata mpath path pattern
        polygon polyline radialgradient rect set stop switch symbol text textpath tspan tref use view annotation
        annotation-xml maction menclose merror mfenced mfrac mi mmultiscripts mn mo mover mpadded mphantom mprescripts
        mroot mrow ms mspace msqrt mstyle msub msubsup msup mtable mtd mtext mtr munder munderover none semantics
        """);

    private static FrozenSet<string> Split(string names) =>
        names.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToFrozenSet(StringComparer.OrdinalIgnoreCase);
}
