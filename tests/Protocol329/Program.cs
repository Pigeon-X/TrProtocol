using Microsoft.Xna.Framework;
using TrProtocol;
using TrProtocol.NetPackets;

int passed = 0;
void Require(bool value, string name)
{
    if (!value) throw new InvalidDataException(name);
    passed++;
}

// Independent wire fixtures, including the 2-byte little-endian frame length.
void Check<T>(T packet, string wire, bool client = false) where T : struct, INetPacket
{
    byte[] frame = Convert.FromHexString(wire.Replace(" ", ""));
    string name = typeof(T).Name;
    var serializer = new PacketSerializer(client);
    Require(serializer.Serialize(packet).SequenceEqual(frame), name + " write");
    using var rental = PacketCodec.SerializeRented(packet);
    Require(rental.Memory.Span.SequenceEqual(frame), name + " codec write");
    using var reader = new BinaryReader(new MemoryStream(frame));
    Require(serializer.Deserialize(reader) is T stream && stream.Equals(packet), name + " stream read");
    Require(PacketCodec.Deserialize(frame, client) is T span && span.Equals(packet), name + " span read");
}

Require(Constants.GameVersion == "1.4.6.2" && Constants.ProtocolVersion == 329, "release");
Require(Constants.tileFrameImportant.Length == 754, "tile count");
Require((byte)MessageID.Count == 166 && (byte)MessageID.DamageNPCAck == 162
    && (byte)MessageID.ServerInfo == 163 && (byte)MessageID.PlayerPlatformInfo == 164
    && (byte)MessageID.CustomServerAck == 165, "message table");
Check(new ClientHello { Version = Constants.VersionString }, "0F00 01 0B 5465727261726961333239");
Check(new LoadPlayer { PlayerSlot = 7, ServerWantsToRunCheckBytesInClientLoopThread = true }, "0500 03 0701", true);
Check(new RequestWorldInfo(), "0300 06");
Check(new RequestTileData { Position = new Point(-1, -1), Team = 0 }, "0C00 08 FFFFFFFF FFFFFFFF 00");
Check(new RequestTileData { Position = new Point(4200, 512), Team = 3 }, "0C00 08 68100000 00020000 03");
Check(new RequestPassword(), "0300 25", true);
Check(new SendPassword { Password = "test" }, "0800 26 0474657374");
Check(new StartPlaying(), "0300 31", true);
Check(new ClientUUID { UUID = "test" }, "0800 44 0474657374");
Check(new TeamChangeFromUI { PlayerSlot = 7, Team = 3 }, "0500 9D 0703");
Check(new CustomServerAck { AckId = 300 }, "0500 A5 AC02");
var chat = new TrProtocol.NetPackets.Modules.NetTextModule
{
    IsServerSide = false,
    TextC2S = new() { Command = "Say", Text = "/0" }
};
byte[] chatFrame = Convert.FromHexString("0C0052010003536179022F30");
Require(new PacketSerializer(false).Serialize(chat).SequenceEqual(chatFrame), "chat write");
var command = (TrProtocol.NetPackets.Modules.NetTextModule)PacketCodec.Deserialize(chatFrame, false);
Require(command.TextC2S?.Text == "/0" && command.ToString().StartsWith("[C2S]"), "chat direction");
var reply = new TrProtocol.NetPackets.Modules.NetTextModule
{
    IsServerSide = true,
    TextS2C = new() { PlayerSlot = 7, Text = new("OK", Terraria.Localization.NetworkText.Mode.Literal), Color = new Color { R = 1, G = 2, B = 3, A = 255 } }
};
var received = (TrProtocol.NetPackets.Modules.NetTextModule)PacketCodec.Deserialize(new PacketSerializer(true).Serialize(reply), true);
Require(received.TextS2C?.Text?.ToString() == "OK" && received.ToString().StartsWith("[S2C]"), "chat response");

var world = new WorldData
{
    MaxTileX = 8400, MaxTileY = 2400, SpawnX = 4200, SpawnY = 512, WorldName = "流光",
    WorldUniqueIDData = new byte[16], ExtraSpawnPoints = []
};
var worldFrame = new PacketSerializer(true).Serialize(world);
Require(worldFrame.AsSpan(9, 8).SequenceEqual(Convert.FromHexString("D020600968100002")), "world bounds/spawn offsets");
var entry = (WorldData)PacketCodec.Deserialize(worldFrame, true);
Require(entry.WorldName == "流光" && entry.SpawnX == 4200 && entry.SpawnY == 512, "world");
var identity = new SyncPlayer { PlayerSlot = 3, Name = "流光A1" };
var player = (SyncPlayer)PacketCodec.Deserialize(new PacketSerializer(false).Serialize(identity), false);
Require(player.Name == identity.Name && player.PlayerSlot == 3, "player");
Check(new SpawnPlayer { PlayerSlot = 3, Position = new Terraria.DataStructures.Point16(4200, 512) },
    "1200 0C 03 6810 0002 00000000 0000 0000 00 00");
foreach (byte[] bad in new byte[][] { [], [2, 0], [4, 0, 1] })
{
    using var stream = new BinaryReader(new MemoryStream(bad));
    try
    {
        new PacketSerializer(false).Deserialize(stream);
        throw new Exception("Stream accepted an incomplete frame.");
    }
    catch (Exception ex) when (ex is EndOfStreamException or InvalidDataException) { passed++; }
    try { PacketCodec.Deserialize(bad, false); }
    catch (InvalidOperationException) { passed++; continue; }
    throw new InvalidDataException("Missing packet ID or truncated frame");
}
Console.WriteLine($"Terraria {Constants.GameVersion} / {Constants.VersionString}  PASS {passed}");