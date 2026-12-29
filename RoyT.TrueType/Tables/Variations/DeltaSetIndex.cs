namespace RoyT.TrueType.Tables.Variations
{
    public readonly struct DeltaSetIndex
    {
        public DeltaSetIndex(ushort outerIndex, ushort innerIndex)
        {
            this.OuterIndex = outerIndex;
            this.InnerIndex = innerIndex;
        }

        public ushort OuterIndex { get; }
        public ushort InnerIndex { get; }

        public static DeltaSetIndex None => new(ushort.MaxValue, ushort.MaxValue);
        public bool IsNone => this.OuterIndex == ushort.MaxValue && this.InnerIndex == ushort.MaxValue;
    }
}
