using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Variations
{
    public readonly struct RegionAxisCoordinates
    {
        public static RegionAxisCoordinates FromReader(FontReader reader) => new()
        {
            StartCoord = reader.ReadInt16BigEndian() / 16384f,
            PeakCoord = reader.ReadInt16BigEndian() / 16384f,
            EndCoord = reader.ReadInt16BigEndian() / 16384f,
        };

        public float StartCoord { get; init; }
        public float PeakCoord { get; init; }
        public float EndCoord { get; init; }

        internal float GetScalar(float coordinate)
        {
            // A non-participating or malformed axis does not scale the region.
            if (PeakCoord == 0 || StartCoord > PeakCoord || PeakCoord > EndCoord ||
                (StartCoord < 0 && EndCoord > 0) || coordinate == PeakCoord)
            {
                return 1;
            }

            if (coordinate <= StartCoord || coordinate >= EndCoord)
            {
                return 0;
            }

            return coordinate < PeakCoord
                ? (coordinate - StartCoord) / (PeakCoord - StartCoord)
                : (EndCoord - coordinate) / (EndCoord - PeakCoord);
        }
    }
}
