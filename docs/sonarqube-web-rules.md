# SonarQube HTML and CSS rules and Lydius

How Lydius's built-in HTML and CSS rules (`lydius.web`) line up with SonarQube's (December 2026).

The keys link to SonarQube's own descriptions; Lydius's titles, texts and code are its own. A Lydius rule can be
narrower than the one of SonarQube: where a rule would need types or data flow, Lydius reports only what one file shows
to be wrong (ADR 0079). Rules about style, names and sizes are off by default (ADR 0069); the rule catalog shows which.

## Covered in HTML

69 of 96 rules.

| SonarQube | Lydius |
| --- | --- |
| [S1134](https://rules.sonarsource.com/web/RSPEC-1134) | `html/todo-comment` |
| [S1135](https://rules.sonarsource.com/web/RSPEC-1135) | `html/todo-comment` |
| [S1827](https://rules.sonarsource.com/web/RSPEC-1827) | `html/obsolete-attribute` |
| [S4084](https://rules.sonarsource.com/web/RSPEC-4084) | `html/media-without-captions` |
| [S4645](https://rules.sonarsource.com/web/RSPEC-4645) | `html/nested-script` |
| [S5148](https://rules.sonarsource.com/web/RSPEC-5148) | `html/missing-noopener` |
| [S5247](https://rules.sonarsource.com/web/RSPEC-5247) | `html/auto-escape-disabled` |
| [S5254](https://rules.sonarsource.com/web/RSPEC-5254) | `html/missing-lang` |
| [S5255](https://rules.sonarsource.com/web/RSPEC-5255) | `html/unnamed-landmark` |
| [S5256](https://rules.sonarsource.com/web/RSPEC-5256) | `html/table-without-headers` |
| [S5258](https://rules.sonarsource.com/web/RSPEC-5258) | `html/layout-table-with-headers` |
| [S5260](https://rules.sonarsource.com/web/RSPEC-5260) | `html/missing-header-reference` |
| [S5264](https://rules.sonarsource.com/web/RSPEC-5264) | `html/object-without-content` |
| [S5725](https://rules.sonarsource.com/web/RSPEC-5725) | `html/missing-integrity` |
| [S6793](https://rules.sonarsource.com/web/RSPEC-6793) | `html/invalid-aria-value` |
| [S6807](https://rules.sonarsource.com/web/RSPEC-6807) | `html/missing-aria-property` |
| [S6811](https://rules.sonarsource.com/web/RSPEC-6811) | `html/unsupported-aria-property` |
| [S6819](https://rules.sonarsource.com/web/RSPEC-6819) | `html/prefer-native-element` |
| [S6821](https://rules.sonarsource.com/web/RSPEC-6821) | `html/invalid-aria-role` |
| [S6822](https://rules.sonarsource.com/web/RSPEC-6822) | `html/redundant-role` |
| [S6823](https://rules.sonarsource.com/web/RSPEC-6823) | `html/aria-activedescendant-not-focusable` |
| [S6824](https://rules.sonarsource.com/web/RSPEC-6824) | `html/unsupported-aria-property` |
| [S6825](https://rules.sonarsource.com/web/RSPEC-6825) | `html/aria-hidden-focusable` |
| [S6827](https://rules.sonarsource.com/web/RSPEC-6827) | `html/missing-link-name` |
| [S6840](https://rules.sonarsource.com/web/RSPEC-6840) | `html/invalid-autocomplete` |
| [S6841](https://rules.sonarsource.com/web/RSPEC-6841) | `html/positive-tabindex` |
| [S6842](https://rules.sonarsource.com/web/RSPEC-6842) | `html/interactive-role-on-structure` |
| [S6843](https://rules.sonarsource.com/web/RSPEC-6843) | `html/interactive-role-on-structure` |
| [S6844](https://rules.sonarsource.com/web/RSPEC-6844) | `html/link-as-button` |
| [S6845](https://rules.sonarsource.com/web/RSPEC-6845) | `html/tabindex-on-static-element` |
| [S6846](https://rules.sonarsource.com/web/RSPEC-6846) | `html/access-key` |
| [S6847](https://rules.sonarsource.com/web/RSPEC-6847) | `html/click-without-key` |
| [S6848](https://rules.sonarsource.com/web/RSPEC-6848) | `html/click-without-key` |
| [S6850](https://rules.sonarsource.com/web/RSPEC-6850) | `html/empty-heading` |
| [S6851](https://rules.sonarsource.com/web/RSPEC-6851) | `html/redundant-alt` |
| [S6852](https://rules.sonarsource.com/web/RSPEC-6852) | `html/role-without-focus` |
| [S6853](https://rules.sonarsource.com/web/RSPEC-6853) | `html/label-without-control` |
| [S7039](https://rules.sonarsource.com/web/RSPEC-7039) | `html/weak-csp` |
| [S7071](https://rules.sonarsource.com/web/RSPEC-7071) | `html/webview-without-protection` |
| [S7074](https://rules.sonarsource.com/web/RSPEC-7074) | `html/webview-without-protection` |
| [S7926](https://rules.sonarsource.com/web/RSPEC-7926) | `html/zoom-disabled` |
| [S7927](https://rules.sonarsource.com/web/RSPEC-7927) | `html/label-not-in-name` |
| [S7929](https://rules.sonarsource.com/web/RSPEC-7929) | `html/autoplay` |
| [S7930](https://rules.sonarsource.com/web/RSPEC-7930) | `html/duplicate-id` |
| [S8697](https://rules.sonarsource.com/web/RSPEC-8697) | `html/srcset-without-descriptor` |
| [S8699](https://rules.sonarsource.com/web/RSPEC-8699) | `html/form-method` |
| [S8720](https://rules.sonarsource.com/web/RSPEC-8720) | `html/aria-role-attribute` |
| [S8732](https://rules.sonarsource.com/web/RSPEC-8732) | `html/misplaced-legend` |
| [S9379](https://rules.sonarsource.com/web/RSPEC-9379) | `html/autofocus` |
| [S9380](https://rules.sonarsource.com/web/RSPEC-9380) | `html/scope-on-cell` |
| AvoidCommentedOutCodeCheck | `html/commented-out-code` |
| DoctypePresenceCheck | `html/missing-doctype` |
| FileLengthCheck | `html/file-too-long` |
| FrameWithoutTitleCheck | `html/missing-frame-title` |
| ImgWithoutAltCheck | `html/missing-alt` |
| ImgWithoutWidthOrHeightCheck | `html/image-without-size` |
| InlineStyleCheck | `html/inline-style` |
| InputWithoutLabelCheck | `html/missing-label` |
| ItemTagNotWithinContainerTagCheck | `html/list-item-outside-list` |
| LinkToNothingCheck | `html/link-as-button` |
| LinksIdenticalTextsDifferentTargetsCheck | `html/ambiguous-link` |
| LongJavaScriptCheck | `html/inline-script-too-long` |
| MetaRefreshCheck | `html/meta-refresh` |
| MouseEventWithoutKeyboardEquivalentCheck | `html/mouse-without-keyboard` |
| PageWithoutFaviconCheck | `html/missing-favicon` |
| PageWithoutTitleCheck | `html/missing-title` |
| TableHeaderHasIdOrScopeCheck | `html/header-without-scope` |
| UnclosedTagCheck | `html/unclosed-element` |
| UnsupportedTagsInHtml5Check | `html/obsolete-element` |

## Left out in HTML

27 rules, each for one of these reasons.

| Reason | SonarQube |
| --- | --- |
| About JSP and JSF, whose files Lydius does not read | DynamicJspIncludeCheck, IllegalTagLibsCheck, JspScriptletCheck, LibraryDependencyCheck, MultiplePageDirectivesCheck, UnifiedExpressionCheck, WhiteSpaceAroundCheck |
| About Flash, which no browser runs | FlashUsesBothObjectAndEmbedCheck |
| Finds what a project has first described (a header, a list, an expression); there is nothing to find without that | [S140](https://rules.sonarsource.com/web/RSPEC-140), [S1436](https://rules.sonarsource.com/web/RSPEC-1436), [S8488](https://rules.sonarsource.com/web/RSPEC-8488), [S8551](https://rules.sonarsource.com/web/RSPEC-8551), [S8687](https://rules.sonarsource.com/web/RSPEC-8687), ChildElementIllegalCheck, ChildElementRequiredCheck, HeaderCheck, IllegalAttributeCheck, IllegalElementCheck, IllegalNamespaceCheck, ParentElementRequiredCheck, RequiredAttributeCheck |
| Layout of the code, which a formatter (`dotnet format`, Prettier, google-java-format, .editorconfig) settles | DoubleQuotesCheck, IllegalTabCheck, MaxLineLengthCheck |
| Nobody can tell from the file whether a table is for layout. `html/layout-table-with-headers` and `html/table-without-headers` find the contradictions | [S5257](https://rules.sonarsource.com/web/RSPEC-5257) |
| Would report every comment, and every text in a page | AvoidHtmlCommentCheck, InternationalizationCheck |

## Covered in CSS

50 of 52 rules.

| SonarQube | Lydius |
| --- | --- |
| [S125](https://rules.sonarsource.com/css/RSPEC-125) | `css/commented-out-code` |
| [S1116](https://rules.sonarsource.com/css/RSPEC-1116) | `css/extra-semicolon` |
| [S1128](https://rules.sonarsource.com/css/RSPEC-1128) | `css/duplicate-import` |
| [S1874](https://rules.sonarsource.com/css/RSPEC-1874) | `css/deprecated-feature` |
| [S4647](https://rules.sonarsource.com/css/RSPEC-4647) | `css/invalid-hex-color` |
| [S4648](https://rules.sonarsource.com/css/RSPEC-4648) | `css/duplicate-font` |
| [S4649](https://rules.sonarsource.com/css/RSPEC-4649) | `css/missing-generic-font` |
| [S4650](https://rules.sonarsource.com/css/RSPEC-4650) | `css/calc-spacing` |
| [S4651](https://rules.sonarsource.com/css/RSPEC-4651) | `css/invalid-gradient-direction` |
| [S4653](https://rules.sonarsource.com/css/RSPEC-4653) | `css/unknown-unit` |
| [S4654](https://rules.sonarsource.com/css/RSPEC-4654) | `css/unknown-property` |
| [S4655](https://rules.sonarsource.com/css/RSPEC-4655) | `css/important-in-keyframes` |
| [S4656](https://rules.sonarsource.com/css/RSPEC-4656) | `css/duplicate-property` |
| [S4657](https://rules.sonarsource.com/css/RSPEC-4657) | `css/shorthand-overrides` |
| [S4658](https://rules.sonarsource.com/css/RSPEC-4658) | `css/empty-rule` |
| [S4659](https://rules.sonarsource.com/css/RSPEC-4659) | `css/unknown-pseudo-class` |
| [S4660](https://rules.sonarsource.com/css/RSPEC-4660) | `css/unknown-pseudo-element` |
| [S4661](https://rules.sonarsource.com/css/RSPEC-4661) | `css/unknown-media-feature` |
| [S4662](https://rules.sonarsource.com/css/RSPEC-4662) | `css/unknown-at-rule` |
| [S4663](https://rules.sonarsource.com/css/RSPEC-4663) | `css/empty-comment` |
| [S4664](https://rules.sonarsource.com/css/RSPEC-4664) | `css/specificity-order` |
| [S4666](https://rules.sonarsource.com/css/RSPEC-4666) | `css/duplicate-selector` |
| [S4667](https://rules.sonarsource.com/css/RSPEC-4667) | `css/empty-file` |
| [S4668](https://rules.sonarsource.com/css/RSPEC-4668) | `css/line-comment` |
| [S4670](https://rules.sonarsource.com/css/RSPEC-4670) | `css/unknown-element-selector` |
| [S7923](https://rules.sonarsource.com/css/RSPEC-7923) | `css/orientation-lock` |
| [S7924](https://rules.sonarsource.com/css/RSPEC-7924) | `css/low-contrast` |
| [S7925](https://rules.sonarsource.com/css/RSPEC-7925) | `html/inline-text-spacing` |
| [S8757](https://rules.sonarsource.com/css/RSPEC-8757) | `css/unknown-annotation` |
| [S8759](https://rules.sonarsource.com/css/RSPEC-8759) | `css/prefixed-at-rule` |
| [S8765](https://rules.sonarsource.com/css/RSPEC-8765) | `css/custom-property-without-var` |
| [S8767](https://rules.sonarsource.com/css/RSPEC-8767) | `css/misplaced-declaration` |
| [S8769](https://rules.sonarsource.com/css/RSPEC-8769) | `css/redundant-nesting` |
| [S8770](https://rules.sonarsource.com/css/RSPEC-8770) | `css/unknown-descriptor` |
| [S8773](https://rules.sonarsource.com/css/RSPEC-8773) | `css/duplicate-keyframe` |
| [S8774](https://rules.sonarsource.com/css/RSPEC-8774) | `css/unmatchable-nth` |
| [S8775](https://rules.sonarsource.com/css/RSPEC-8775) | `css/invalid-descriptor-value` |
| [S8776](https://rules.sonarsource.com/css/RSPEC-8776) | `css/nesting-without-parent` |
| [S8777](https://rules.sonarsource.com/css/RSPEC-8777) | `css/invalid-at-rule-prelude` |
| [S8778](https://rules.sonarsource.com/css/RSPEC-8778) | `css/late-import` |
| [S9423](https://rules.sonarsource.com/css/RSPEC-9423) | `css/important` |
| [S9424](https://rules.sonarsource.com/css/RSPEC-9424) | `css/invalid-keyword` |
| [S9440](https://rules.sonarsource.com/css/RSPEC-9440) | `css/motion-without-preference` |
| [S9441](https://rules.sonarsource.com/css/RSPEC-9441) | `css/missing-font-display` |
| [S9442](https://rules.sonarsource.com/css/RSPEC-9442) | `css/invalid-grid-areas` |
| [S9448](https://rules.sonarsource.com/css/RSPEC-9448) | `css/unknown-function` |
| [S9449](https://rules.sonarsource.com/css/RSPEC-9449) | `css/transition-all` |
| [S9450](https://rules.sonarsource.com/css/RSPEC-9450) | `css/duplicate-property` |
| [S9451](https://rules.sonarsource.com/css/RSPEC-9451) | `css/irregular-whitespace` |
| [S9452](https://rules.sonarsource.com/css/RSPEC-9452) | `css/invalid-media-value` |

## Left out in CSS

2 rules, each for one of these reasons.

| Reason | SonarQube |
| --- | --- |
| Reported by the compiler or when the file is read, not by a rule | [S2260](https://rules.sonarsource.com/css/RSPEC-2260), [S4652](https://rules.sonarsource.com/css/RSPEC-4652) |
