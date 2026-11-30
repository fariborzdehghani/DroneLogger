using System.Buffers.Binary;
using System.IO;

namespace DroneLogger.Classes;

internal static class LiveSerialProtocol
{
    public const string Marker = "LiveLog=";
    private const int PreviousBlobSize = 128 + FlightLogProtocol.Srf05TraceRecordSize;
    private const int BmpBlobSize = 128 + FlightLogProtocol.Bmp280FullRecordSize;
    private const int CurrentBlobSize = 128 + FlightLogProtocol.AltitudeFusionRecordSize;
    public const int IntervalMs = 100;

    public static FlightLogSession DecodeLine(string line)
    {
        int encodedLength = line.Length - Marker.Length;
        if (!line.StartsWith(Marker, StringComparison.Ordinal) ||
            (encodedLength != 4 * ((PreviousBlobSize + 4) / 3) &&
             encodedLength != 4 * ((BmpBlobSize + 4) / 3) &&
             encodedLength != 4 * ((CurrentBlobSize + 4) / 3)))
            throw new InvalidDataException("Invalid full-precision serial frame length.");
        byte[] packet;
        try { packet = Convert.FromBase64String(line[Marker.Length..]); }
        catch (FormatException ex) { throw new InvalidDataException("Invalid serial frame encoding.", ex); }
        int blobSize = packet.Length - 2;
        if (blobSize is not (PreviousBlobSize or BmpBlobSize or CurrentBlobSize) ||
            BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(blobSize)) !=
            FlightLogProtocol.Crc16(packet.AsSpan(0, blobSize)))
            throw new InvalidDataException("Serial frame checksum failed; sample discarded.");
        return FlightLogSession.Decode(packet[..blobSize], liveSample: true);
    }
}
