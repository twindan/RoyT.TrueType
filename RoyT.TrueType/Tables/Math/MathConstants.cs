namespace RoyT.TrueType.Tables.Mathematics
{
    public sealed class MathConstants
    {
        public short ScriptPercentScaleDown { get; init; }
        public short ScriptScriptPercentScaleDown { get; init; }
        public ushort DelimitedSubFormulaMinHeight { get; init; }
        public ushort DisplayOperatorMinHeight { get; init; }
        public MathValueRecord MathLeading { get; init; } = new(0, null);
        public MathValueRecord AxisHeight { get; init; } = new(0, null);
        public MathValueRecord AccentBaseHeight { get; init; } = new(0, null);
        public MathValueRecord FlattenedAccentBaseHeight { get; init; } = new(0, null);
        public MathValueRecord SubscriptShiftDown { get; init; } = new(0, null);
        public MathValueRecord SubscriptTopMax { get; init; } = new(0, null);
        public MathValueRecord SubscriptBaselineDropMin { get; init; } = new(0, null);
        public MathValueRecord SuperscriptShiftUp { get; init; } = new(0, null);
        public MathValueRecord SuperscriptShiftUpCramped { get; init; } = new(0, null);
        public MathValueRecord SuperscriptBottomMin { get; init; } = new(0, null);
        public MathValueRecord SuperscriptBaselineDropMax { get; init; } = new(0, null);
        public MathValueRecord SubSuperscriptGapMin { get; init; } = new(0, null);
        public MathValueRecord SuperscriptBottomMaxWithSubscript { get; init; } = new(0, null);
        public MathValueRecord SpaceAfterScript { get; init; } = new(0, null);
        public MathValueRecord UpperLimitGapMin { get; init; } = new(0, null);
        public MathValueRecord UpperLimitBaselineRiseMin { get; init; } = new(0, null);
        public MathValueRecord LowerLimitGapMin { get; init; } = new(0, null);
        public MathValueRecord LowerLimitBaselineDropMin { get; init; } = new(0, null);
        public MathValueRecord StackTopShiftUp { get; init; } = new(0, null);
        public MathValueRecord StackTopDisplayStyleShiftUp { get; init; } = new(0, null);
        public MathValueRecord StackBottomShiftDown { get; init; } = new(0, null);
        public MathValueRecord StackBottomDisplayStyleShiftDown { get; init; } = new(0, null);
        public MathValueRecord StackGapMin { get; init; } = new(0, null);
        public MathValueRecord StackDisplayStyleGapMin { get; init; } = new(0, null);
        public MathValueRecord StretchStackTopShiftUp { get; init; } = new(0, null);
        public MathValueRecord StretchStackBottomShiftDown { get; init; } = new(0, null);
        public MathValueRecord StretchStackGapAboveMin { get; init; } = new(0, null);
        public MathValueRecord StretchStackGapBelowMin { get; init; } = new(0, null);
        public MathValueRecord FractionNumeratorShiftUp { get; init; } = new(0, null);
        public MathValueRecord FractionNumeratorDisplayStyleShiftUp { get; init; } = new(0, null);
        public MathValueRecord FractionDenominatorShiftDown { get; init; } = new(0, null);
        public MathValueRecord FractionDenominatorDisplayStyleShiftDown { get; init; } = new(0, null);
        public MathValueRecord FractionNumeratorGapMin { get; init; } = new(0, null);
        public MathValueRecord FractionNumDisplayStyleGapMin { get; init; } = new(0, null);
        public MathValueRecord FractionRuleThickness { get; init; } = new(0, null);
        public MathValueRecord FractionDenominatorGapMin { get; init; } = new(0, null);
        public MathValueRecord FractionDenomDisplayStyleGapMin { get; init; } = new(0, null);
        public MathValueRecord SkewedFractionHorizontalGap { get; init; } = new(0, null);
        public MathValueRecord SkewedFractionVerticalGap { get; init; } = new(0, null);
        public MathValueRecord OverbarVerticalGap { get; init; } = new(0, null);
        public MathValueRecord OverbarRuleThickness { get; init; } = new(0, null);
        public MathValueRecord OverbarExtraAscender { get; init; } = new(0, null);
        public MathValueRecord UnderbarVerticalGap { get; init; } = new(0, null);
        public MathValueRecord UnderbarRuleThickness { get; init; } = new(0, null);
        public MathValueRecord UnderbarExtraDescender { get; init; } = new(0, null);
        public MathValueRecord RadicalVerticalGap { get; init; } = new(0, null);
        public MathValueRecord RadicalDisplayStyleVerticalGap { get; init; } = new(0, null);
        public MathValueRecord RadicalRuleThickness { get; init; } = new(0, null);
        public MathValueRecord RadicalExtraAscender { get; init; } = new(0, null);
        public MathValueRecord RadicalKernBeforeDegree { get; init; } = new(0, null);
        public MathValueRecord RadicalKernAfterDegree { get; init; } = new(0, null);
        public short RadicalDegreeBottomRaisePercent { get; init; }
    }
}
