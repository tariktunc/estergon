using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Godot;

namespace Estergon;

/// <summary>
/// Dosyası tek başına dağıtılamayan karakterin ağı ve üç kaplaması, oyunun kendi düzeninde tek dosyada (hareket.ehr gibi). Düz hâlleri ne pakette
/// ne açık depoda bulunur; karakter ancak Characters.cs içinde açılınca listeye girer. Karıştırma dosyanın sıradan araçlarla açılmasını önler,
/// gizli bir anahtara dayanmaz.
/// Düzen: "EHR2", ardından AES'ten geçmiş gzip: ağın yüzeyleri, renk, normal ve yüzey dokusu. Kaynak/asker/karakter/kapat.gd yazar.
/// </summary>
public static class SealedModel
{
    private static string PathOf(string file) => $"res://Varliklar/asker/{file}.ehr";

    public static bool Has(string file) => Godot.FileAccess.FileExists(PathOf(file));

    public static (Mesh Body, Texture2D[] Skin) Open(string file)
    {
        byte[] data = Godot.FileAccess.GetFileAsBytes(PathOf(file));
        if (data.Length < 20 || !data.AsSpan(0, 4).SequenceEqual("EHR2"u8)) throw new InvalidDataException($"{file} karakterinin dosyası bu sürümün değil.");
        byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes("ESTERGON " + file));
        using var aes = Aes.Create();
        aes.Key = key;
        using var plain = new MemoryStream();
        using (var gzip = new GZipStream(new MemoryStream(aes.DecryptCbc(data.AsSpan(4), key.AsSpan(0, 16))), CompressionMode.Decompress)) gzip.CopyTo(plain);

        Godot.Collections.Array parts = GD.BytesToVar(plain.ToArray()).AsGodotArray();
        var body = new ArrayMesh { ResourceName = file };
        body.Set("_surfaces", parts[0]);
        Texture2D Skin(Godot.Collections.Array image) =>
            ImageTexture.CreateFromImage(Image.CreateFromData(image[0].AsInt32(), image[1].AsInt32(), true, (Image.Format)image[2].AsInt32(), image[3].AsByteArray()));
        return (body, [.. parts.Skip(1).Select(part => Skin(part.AsGodotArray()))]);
    }
}
