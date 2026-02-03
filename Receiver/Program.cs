using System.Net;
using System.Net.Sockets;
using System.Buffers.Binary;
using System.Text;

Console.WriteLine("Starting UDP Receiver on 239.255.1.100:7000...");

using var udpClient = new UdpClient();
udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, 7000));
udpClient.JoinMulticastGroup(IPAddress.Parse("239.255.1.100"));

Console.WriteLine("Listening for messages...");



while (true)
{
    try
    {
        var endpoint = new IPEndPoint(IPAddress.Any, 0);
        byte[] data = udpClient.Receive(ref endpoint);
        
        Console.WriteLine($"\n--- Received {data.Length} bytes from {endpoint} ---");
        
        if (data.Length >= 16)
        {
            byte[] headerBytes = new byte[16];
            Array.Copy(data, 0, headerBytes, 0, 1);
            string headerString = Encoding.UTF8.GetString(headerBytes);
            Console.WriteLine($"Header as UTF-8: {headerString}");
        }


        if (data.Length < 16)
        {
            Console.WriteLine("ERROR: Message too short for header");
            continue;
        }

        var message = ParseMessage(data);
        message.Display();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

static Message ParseMessage(byte[] data)
{
    int offset = 0;
    
    // Parse header (all big-endian/network byte order)
    ushort messageId = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset, 2));
    offset += 2;
    
    // Parse dataInfo_t (10 bytes)
    var messageInfo = ParseDataInfo(data.AsSpan(offset, 10));
    offset += 10;
    
    ushort headerSize = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset, 2));
    offset += 2;
    
    ushort bodySize = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset, 2));
    offset += 2;
    
    // Validate header size
    if (headerSize != 16)
    {
        Console.WriteLine($"WARNING: Header size is {headerSize}, expected 16");
    }
    
    // Parse body
    byte[] body = new byte[bodySize];
    if (offset + bodySize <= data.Length)
    {
        Array.Copy(data, offset, body, 0, bodySize);
    }
    else
    {
        Console.WriteLine($"WARNING: Body size mismatch. Expected {bodySize}, available {data.Length - offset}");
    }
    
    // Parse message-specific body based on message ID
    object? parsedBody = messageId switch
    {
        0xF001 => ParseSystemTracksMessage(body),
        _ => null
    };
    
    return new Message
    {
        MessageId = messageId,
        MessageInfo = messageInfo,
        HeaderSize = headerSize,
        BodySize = bodySize,
        Body = body,
        ParsedBody = parsedBody
    };
}

static SystemTracksMessage ParseSystemTracksMessage(byte[] body)
{
    if (body.Length < 2)
    {
        Console.WriteLine("ERROR: Body too short for System Tracks message");
        return new SystemTracksMessage { NumberOfTracks = 0, Tracks = [] };
    }
    
    int offset = 0;
    ushort numberOfTracks = BinaryPrimitives.ReadUInt16BigEndian(body.AsSpan(offset, 2));
    offset += 2;
    
        var tracks = new List<TrackData>();
        
        for (int i = 0; i < numberOfTracks; i++)
        {
            if (offset + 184 > body.Length)
            {
                Console.WriteLine($"WARNING: Incomplete track data at track #{i + 1}");
                break;
            }
            
            var track = ParseTrackData(body.AsSpan(offset, 184));
            tracks.Add(track);
            offset += 184;
        }
    
    return new SystemTracksMessage
    {
        NumberOfTracks = numberOfTracks,
        Tracks = tracks
    };
}

static TrackData ParseTrackData(Span<byte> data)
{
    int offset = 0;
    
    ushort systemTrackId = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
    offset += 2;
    
    string systemTrackNumber = Encoding.ASCII.GetString(data.Slice(offset, 6)).TrimEnd();
    offset += 6;
    
    string link16TrackNumber = Encoding.ASCII.GetString(data.Slice(offset, 6)).TrimEnd();
    offset += 6;
    
    string link22TrackNumber = Encoding.ASCII.GetString(data.Slice(offset, 6)).TrimEnd();
    offset += 6;
    
    ulong measurementTime = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset, 8));
    offset += 8;
    
    // Track Position (16 bytes) - position_t - TODO: Need definition
    byte[] trackPositionRaw = data.Slice(offset, 16).ToArray();
    offset += 16;
    
    ushort depthHeightValid = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
    offset += 2;
    
    double depthHeight = BinaryPrimitives.ReadDoubleBigEndian(data.Slice(offset, 8));
    offset += 8;
    
    ushort speedCourseValid = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
    offset += 2;
    
    double trackCourse = BinaryPrimitives.ReadDoubleBigEndian(data.Slice(offset, 8));
    offset += 8;
    
    double trackSpeed = BinaryPrimitives.ReadDoubleBigEndian(data.Slice(offset, 8));
    offset += 8;
    
    byte trackType = data[offset];
    offset += 1;
    
    double trackBearing = BinaryPrimitives.ReadDoubleBigEndian(data.Slice(offset, 8));
    offset += 8;
    
    // Track Accuracy (54 bytes) - Track_Accuracy_t - TODO: Need definition
    byte[] trackAccuracyRaw = data.Slice(offset, 54).ToArray();
    offset += 54;
    
    string sourceOfTrack = Encoding.ASCII.GetString(data.Slice(offset, 10)).TrimEnd();
    offset += 10;
    
    ushort sensorsTracking = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
    offset += 2;
    
    byte weaponAllocationStatus = data[offset];
    offset += 1;
    
    byte simulationStatus = data[offset];
    offset += 1;
    
    string radioCallSign = Encoding.ASCII.GetString(data.Slice(offset, 10)).TrimEnd();
    offset += 10;
    
    string freeText = Encoding.ASCII.GetString(data.Slice(offset, 10)).TrimEnd();
    offset += 10;
    
    string trackSymbolId = Encoding.ASCII.GetString(data.Slice(offset, 15)).TrimEnd();
    offset += 15;
    
    return new TrackData
    {
        SystemTrackId = systemTrackId,
        SystemTrackNumber = systemTrackNumber,
        Link16TrackNumber = link16TrackNumber,
        Link22TrackNumber = link22TrackNumber,
        MeasurementTime = measurementTime,
        TrackPositionRaw = trackPositionRaw,
        DepthHeightValid = depthHeightValid,
        DepthHeight = depthHeight,
        SpeedCourseValid = speedCourseValid,
        TrackCourse = trackCourse,
        TrackSpeed = trackSpeed,
        TrackType = trackType,
        TrackBearing = trackBearing,
        TrackAccuracyRaw = trackAccuracyRaw,
        SourceOfTrack = sourceOfTrack,
        SensorsTracking = sensorsTracking,
        WeaponAllocationStatus = weaponAllocationStatus,
        SimulationStatus = simulationStatus,
        RadioCallSign = radioCallSign,
        FreeText = freeText,
        TrackSymbolId = trackSymbolId
    };
}

static DataInfo ParseDataInfo(Span<byte> data)
{
    ushort dataValid = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(0, 2));
    ulong timeStamp = BinaryPrimitives.ReadUInt64BigEndian(data.Slice(2, 8));
    
    return new DataInfo
    {
        DataValid = dataValid,
        TimeStampMicroseconds = timeStamp
    };
}

record Message
{
    public ushort MessageId { get; init; }
    public DataInfo MessageInfo { get; init; }
    public ushort HeaderSize { get; init; }
    public ushort BodySize { get; init; }
    public byte[] Body { get; init; }
    public object? ParsedBody { get; init; }

    public string MessageName => MessageId switch
    {
        0xF001 => "System Tracks",
        0xF002 => "Deleted System Tracks",
        0xF003 => "Track Number Assignment",
        0xF101 => "C2 Tracks",
        _ => "Unknown"
    };

    public void Display()
    {
        Console.WriteLine($"Message ID: 0x{MessageId:X4} ({MessageName})");
        Console.WriteLine($"Header Size: {HeaderSize} bytes");
        Console.WriteLine($"Body Size: {BodySize} bytes");
        MessageInfo.Display();
        
        if (ParsedBody is SystemTracksMessage systemTracks)
        {
            Console.WriteLine($"\n=== System Tracks: {systemTracks.NumberOfTracks} tracks ===");
            foreach (var track in systemTracks.Tracks)
            {
                track.Display();
            }
        }
    }
}

record DataInfo
{
    public ushort DataValid { get; init; }
    public ulong TimeStampMicroseconds { get; init; }
    
    public bool IsValid => DataValid == 1;
    public DateTime DateTime => DateTimeOffset.FromUnixTimeMilliseconds((long)(TimeStampMicroseconds / 1000)).DateTime;

    public void Display()
    {
        Console.WriteLine($"  Data Valid: {DataValid} ({(IsValid ? "VALID" : "NOT VALID")})");
        Console.WriteLine($"  TimeStamp: {TimeStampMicroseconds} μs");
        Console.WriteLine($"  DateTime: {DateTime:yyyy-MM-dd HH:mm:ss.ffffff} UTC");
    }
}

record SystemTracksMessage
{
    public ushort NumberOfTracks { get; init; }
    public List<TrackData> Tracks { get; init; }
}

record TrackData
{
    public ushort SystemTrackId { get; init; }
    public string SystemTrackNumber { get; init; }
    public string Link16TrackNumber { get; init; }
    public string Link22TrackNumber { get; init; }
    public ulong MeasurementTime { get; init; }
    public byte[] TrackPositionRaw { get; init; }
    public ushort DepthHeightValid { get; init; }
    public double DepthHeight { get; init; }
    public ushort SpeedCourseValid { get; init; }
    public double TrackCourse { get; init; }
    public double TrackSpeed { get; init; }
    public byte TrackType { get; init; }
    public double TrackBearing { get; init; }
    public byte[] TrackAccuracyRaw { get; init; }
    public string SourceOfTrack { get; init; }
    public ushort SensorsTracking { get; init; }
    public byte WeaponAllocationStatus { get; init; }
    public byte SimulationStatus { get; init; }
    public string RadioCallSign { get; init; }
    public string FreeText { get; init; }
    public string TrackSymbolId { get; init; }

    public DateTime MeasurementDateTime => DateTimeOffset.FromUnixTimeMilliseconds((long)(MeasurementTime / 1000)).DateTime;
    public string TrackTypeString => TrackType switch { 0 => "Point", 1 => "Bearing", 2 => "Special Point", _ => "Unknown" };
    public string WeaponStatusString => WeaponAllocationStatus switch { 0 => "Not Engaged", 1 => "Assigned", 2 => "Engaged", _ => "Unknown" };
    public string SimulationString => SimulationStatus switch { 0 => "Live", 1 => "Simulated", _ => "Unknown" };

    public void Display()
    {
        Console.WriteLine($"\n  --- Track ID: {SystemTrackId} ({SystemTrackNumber}) ---");
        Console.WriteLine($"    Type: {TrackTypeString} | Status: {WeaponStatusString} | Source: {SourceOfTrack}");
        Console.WriteLine($"    Course: {TrackCourse:F2}° | Speed: {TrackSpeed:F2} m/s | Bearing: {TrackBearing:F2}°");
        Console.WriteLine($"    Depth/Height: {DepthHeight:F2} m (Valid: {DepthHeightValid == 1})");
        Console.WriteLine($"    Link16: {Link16TrackNumber} | Link22: {Link22TrackNumber}");
        Console.WriteLine($"    Call Sign: {RadioCallSign} | SIDC: {TrackSymbolId}");
        Console.WriteLine($"    Sensors: 0x{SensorsTracking:X4} | Simulation: {SimulationString}");
        Console.WriteLine($"    Measurement Time: {MeasurementDateTime:yyyy-MM-dd HH:mm:ss.ffffff} UTC");
        if (!string.IsNullOrWhiteSpace(FreeText))
            Console.WriteLine($"    Free Text: {FreeText}");
    }
}