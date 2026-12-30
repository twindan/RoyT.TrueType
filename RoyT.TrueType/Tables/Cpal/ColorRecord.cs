using RoyT.TrueType.IO;

namespace RoyT.TrueType.Tables.Cpal
{
    /// <summary>
    /// An sRGB color with straight (non-premultiplied) alpha.
    /// </summary>
    public readonly record struct ColorRecord(byte Red, byte Green, byte Blue, byte Alpha)
    {
        public static ColorRecord FromReader(FontReader reader)
        {
            // CPAL stores the channels in BGRA order.
            var blue = reader.ReadByte();
            var green = reader.ReadByte();
            var red = reader.ReadByte();
            return new(red, green, blue, reader.ReadByte());
        }
    }
}
