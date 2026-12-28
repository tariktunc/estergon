using System;
using Godot;

namespace Estergon;

/// <summary>
/// Yeteneklerin iletileri. Adları "Refuse"dan sonra sıralanır (Net.cs'teki açıklama). Bedendeki etkiler her paketteki durum baytından okunur;
/// iletiler yalnız isteği, reddi, başlangıç gösterisini ve yerdeki nesneleri taşır.
/// </summary>
public partial class Net
{
    /// <summary>Konuk: yetenek istiyorum. Yer yollanmaz; oda sahibi askerin kendi bildiği yerinden hesaplar.</summary>
    public void AskSkill(int request, byte life, SkillSlot slot, Vector2 aim)
    {
        if (IsClient) RpcId(1, MethodName.SkillAsked, request, (int)life, (int)slot, aim.X, aim.Y);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SkillAsked(int request, int life, int slot, float yaw, float pitch)
    {
        if (IsHost) _match()?.RemoteSkill(Multiplayer.GetRemoteSenderId(), request, life, slot, yaw, pitch);
    }

    public void RefuseSkill(int peer, int request, int slot, Refusal reason) => ToReady(peer, MethodName.SkillRefused, request, slot, (int)reason);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SkillRefused(int request, int slot, int reason) =>
        _match()?.ShowSkillRefused(request, slot, (Refusal)Mathf.Clamp(reason, 0, Enum.GetValues<Refusal>().Length - 1));

    /// <summary>Bir yetenek başladı. Nesne koyan yetenekte nesnenin kendisi ayrı gider (SendObject): T'ninki hazırlıktan sonra konur.</summary>
    public void SendSkill(Soldier soldier, SkillSlot slot, float age, int only = 0) =>
        ToReady(only, MethodName.SkillShown, 0, soldier.Id, (int)soldier.Skill.Kit[slot]!.Kind, soldier.GlobalPosition, soldier.Skill.Aim, (int)soldier.Team, age);

    /// <summary>Yere bir nesne kondu. Numarası sıfırdan büyüktür; SkillOver onunla bitirir.</summary>
    public void SendObject(SkillObject thing, int only = 0) =>
        ToReady(only, MethodName.SkillShown, thing.Id, thing.Owner.Id, (int)thing.Kind, thing.Place, new Vector2(thing.Yaw, 0f), (int)thing.Side, thing.Age);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SkillShown(int id, int soldier, int kind, Vector3 place, Vector2 aim, int team, float age)
    {
        if (id > 0) _match()?.ShowObject(id, soldier, kind, place, aim.X, team, age);
        else _match()?.ShowSkill(soldier, kind, age);
    }

    /// <summary>Yerdeki nesne kırıldı, işini bitirdi (çalan çıngırak) ya da süresi doldu.</summary>
    public void SendSkillOver(int id, bool broken, bool spent) => ToReady(0, MethodName.SkillOver, id, broken, spent);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SkillOver(int id, bool broken, bool spent) => _match()?.ShowSkillOver(id, broken, spent);

    /// <summary>Görülen düşmanların (KULAK'ta gürültünün) durağan yerleri; yalnız görmeye hakkı olan konuğa gider.</summary>
    public void SendSeen(int peer, SkillKind kind, Vector3[] places, float[] yaws, float time) => ToReady(peer, MethodName.SkillSeen, (int)kind, places, yaws, time);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SkillSeen(int kind, Vector3[] places, float[] yaws, float time) => _match()?.ShowSeen(kind, places, yaws, time);

    /// <summary>Ortak paketin sonuna konuğun yalnız kendisine giden altı bayt eklenir; dizi konuklar arasında yeniden kullanılır.</summary>
    private void SendPrivate(byte[] common, Match? match)
    {
        byte[] data = new byte[common.Length + SkillState.PrivateSize];
        common.CopyTo(data, 0);
        Span<byte> own = data.AsSpan(common.Length);
        LargestPacket = Mathf.Max(LargestPacket, data.Length);
        foreach (int peer in _ready)
        {
            own.Clear();
            match?.SoldierOf(peer)?.Skill.Pack(own);
            RpcId(peer, MethodName.State, data); // Dizi burada kopyalanır.
        }
    }
}
