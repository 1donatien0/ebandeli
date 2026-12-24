using Ebandeli.Services;

namespace Ebandeli.Tests;

public class UserIdentityTests
{
    [Theory]
    [InlineData("BYAKOMBE", "Byakombe")]
    [InlineData("DONATIEN BYAKOMBE", "Donatien Byakombe")]
    [InlineData("Donatien Byakombe", "Donatien Byakombe")]
    [InlineData("  marie  ", "marie")]
    [InlineData("X", "X")]
    [InlineData("1234", "1234")]
    public void Un_nom_en_majuscules_prend_une_majuscule_initiale(string name, string expected) =>
        Assert.Equal(expected, UserIdentity.Tidy(name));

    [Theory]
    [InlineData("Donatien Byakombe", "DB")]
    [InlineData("donatien  byakombe junior", "DB")]
    [InlineData("Byakombe", "B")]
    [InlineData("élodie", "É")]
    [InlineData("", "•")]
    [InlineData("   ", "•")]
    public void Les_initiales_viennent_du_prenom_et_du_nom(string name, string expected) =>
        Assert.Equal(expected, UserIdentity.Initials(name));

    [Fact]
    public void La_plus_grande_image_d_un_fichier_de_compte_est_retenue()
    {
        var small = Jpeg(100);
        var large = Jpeg(400);
        var data = new byte[] { 1, 2, 3 }.Concat(small).Concat(new byte[] { 9, 9 }).Concat(large).Concat(new byte[] { 7 }).ToArray();

        Assert.Equal(large, UserIdentity.LargestImage(data));
    }

    [Fact]
    public void Une_image_trop_petite_est_ignoree() =>
        Assert.Null(UserIdentity.LargestImage(Jpeg(40)));

    [Fact]
    public void La_photo_la_plus_recente_est_lue()
    {
        using var folder = new TemporaryFolder();
        var old = folder.AddFile("ancienne.png");
        File.WriteAllBytes(old, Enumerable.Repeat((byte)1, 64).ToArray());
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-3));
        var recent = folder.AddFile("compte.accountpicture-ms");
        var picture = Jpeg(300);
        File.WriteAllBytes(recent, new byte[] { 0, 0 }.Concat(picture).ToArray());

        Assert.Equal(picture, UserIdentity.ReadPhotoBytes(folder.FullPath));
    }

    [Fact]
    public void Sans_dossier_de_photos_il_n_y_a_pas_de_photo() =>
        Assert.Null(UserIdentity.ReadPhotoBytes(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));

    [Fact]
    public void Une_image_illisible_ne_s_affiche_pas() =>
        Assert.Null(UserIdentity.Decode([1, 2, 3, 4]));

    // Un faux JPEG : marqueur de début, contenu neutre, marqueur de fin.
    private static byte[] Jpeg(int length)
    {
        var data = new byte[length];
        Array.Fill(data, (byte)0x11);
        data[0] = 0xFF; data[1] = 0xD8; data[2] = 0xFF;
        data[^2] = 0xFF; data[^1] = 0xD9;
        return data;
    }
}
