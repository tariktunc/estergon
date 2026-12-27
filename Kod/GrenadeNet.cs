using Godot;

namespace Estergon;

/// <summary>Bombaların ağ mesajları: konuk yalnız "attım" der, gerisini oda sahibi duyurur.</summary>
public partial class Net
{
    // ---------------------------------------------------------------- Oda sahibinden konuklara

    /// <summary>Bir bomba uçuyor. token, atan konuğun kendi numarasıdır; başkaları için önemsizdir.</summary>
    public void SendGrenade(int id, int owner, int kind, Vector3 from, Vector3 velocity, float age, int token, int only = 0) =>
        ToReady(only, MethodName.ThrowShown, id, owner, kind, from, velocity, age, token);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ThrowShown(int id, int owner, int kind, Vector3 from, Vector3 velocity, float age, int token) =>
        _match()?.Grenades.ShowGrenade(id, owner, kind, from, velocity, age, token);

    /// <summary>Bomba açıldı; ids ve times flaşın kör ettikleri ve süreleridir.</summary>
    public void SendBurst(int id, int kind, int owner, Vector3 at, float age, int[] ids, float[] times, int only = 0) =>
        ToReady(only, MethodName.ThrowBurst, id, kind, owner, at, age, ids, times);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ThrowBurst(int id, int kind, int owner, Vector3 at, float age, int[] ids, float[] times) =>
        _match()?.Grenades.ShowBurst(id, kind, owner, at, age, ids, times);

    /// <summary>Atış kabul edilmedi: bomba konuğun kemerine döner.</summary>
    public void SendThrowRefused(int peer, int token, int[] left) => ToReady(peer, MethodName.ThrowRefused, token, left);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ThrowRefused(int token, int[] left) => _match()?.Grenades.ShowRefused(token, left);

    // ---------------------------------------------------------------- Konuktan oda sahibine

    public void SendThrow(int kind, int token, Vector3 from, Vector3 velocity)
    {
        if (IsClient) RpcId(1, MethodName.ThrowAsked, kind, token, from, velocity);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ThrowAsked(int kind, int token, Vector3 from, Vector3 velocity)
    {
        if (IsHost && from.IsFinite() && velocity.IsFinite()) _match()?.Grenades.RemoteThrow(Multiplayer.GetRemoteSenderId(), kind, token, from, velocity);
    }
}
