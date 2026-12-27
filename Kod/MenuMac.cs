using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>macOS'ta internet odasına ilk girişten önceki izin uyarısı.</summary>
public partial class Menu
{
    /// <summary>
    /// macOS parola sorarsa oyun yanıtlanana dek donmuş görünür; oyuncu bunu önceden bilsin. Vazgeçerse (Esc de olur) false döner.
    /// Süren maçın üstüne pencere açılmaz.
    /// </summary>
    public async Task<bool> WarnMac()
    {
        if (Playing() is not null) return true;
        var answer = new TaskCompletionSource<bool>();
        Label text = Ui.Text(Words.Of("macOS, internet odası için parolanı sorabilir. Sorarsa Her Zaman İzin Ver'i seç. Yanıtlayana kadar oyun bekler."), 24);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.CustomMinimumSize = new Vector2(700f, 0f);
        HBoxContainer row = Ask("garaj", Words.Of("macOS İZİN SORABİLİR"), text,
            Ui.Button(Words.Of("DEVAM"), 26, () => answer.TrySetResult(true), ButtonLook.Primary),
            Ui.Button(Words.Of("VAZGEÇ"), 26, () => answer.TrySetResult(false)));
        _back = () => answer.TrySetResult(false);
        Journal.Screen("macOS izin uyarısı"); // Oyun burada beklerse hata kaydından anlaşılsın.
        if (!await answer.Task) return false;

        _back = null;
        Label status = Ui.Text(Words.Of("İnternete bağlanılıyor…"), 26, Palette.Accent, HorizontalAlignment.Center);
        status.CustomMinimumSize = row.Size; // Pencerenin boyu değişmesin.
        row.AddSibling(status);
        row.Visible = false;
        // İlki basılan karenin kendisidir; sonraki ikisinde yazı ekrana çizilmiş olur.
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return true;
    }
}
