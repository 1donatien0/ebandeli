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

        Assert.Equal(picture, UserIdentity.ReadPhotoBytes(folder.FullPath, NoRegistry));
    }

    [Fact]
    public void Sans_dossier_de_photos_il_n_y_a_pas_de_photo() =>
        Assert.Null(UserIdentity.ReadPhotoBytes(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()), NoRegistry));

    [Fact]
    public void Une_image_illisible_ne_s_affiche_pas() =>
        Assert.Null(UserIdentity.Decode([1, 2, 3, 4]));

    [Fact]
    public void La_photo_d_un_compte_local_prend_la_taille_de_192_pixels()
    {
        using var folder = new TemporaryFolder();
        var values = Sizes(folder, 32, 96, 192, 448, 1080);

        Assert.Equal(values["Image192"], UserIdentity.PickLocalPhoto(values));
    }

    [Fact]
    public void Sans_grande_taille_la_plus_grande_photo_est_prise()
    {
        using var folder = new TemporaryFolder();
        var values = Sizes(folder, 32, 96);

        Assert.Equal(values["Image96"], UserIdentity.PickLocalPhoto(values));
    }

    [Fact]
    public void Les_photos_absentes_et_les_autres_valeurs_sont_ignorees()
    {
        using var folder = new TemporaryFolder();
        var values = new Dictionary<string, string>(Sizes(folder, 48))
        {
            ["Image192"] = Path.Combine(folder.FullPath, "absente.jpg"),
            ["SourceId"] = folder.AddFile("autre.jpg"),
            ["Image"] = folder.AddFile("sans-taille.jpg")
        };

        Assert.Equal(values["Image48"], UserIdentity.PickLocalPhoto(values));
        Assert.Null(UserIdentity.PickLocalPhoto(NoRegistry));
    }

    [Fact]
    public void La_photo_du_registre_passe_avant_le_dossier()
    {
        using var folder = new TemporaryFolder();
        var picture = Jpeg(300);
        var local = folder.AddFile("locale", "Image192.jpg");
        File.WriteAllBytes(local, picture);
        File.WriteAllBytes(folder.AddFile("compte.png"), Enumerable.Repeat((byte)1, 64).ToArray());

        Assert.Equal(picture, UserIdentity.ReadPhotoBytes(folder.FullPath, new Dictionary<string, string> { ["Image192"] = local }));
    }

    [Fact]
    public void Sans_photo_dans_le_registre_le_dossier_est_lu()
    {
        using var folder = new TemporaryFolder();
        var plain = Enumerable.Repeat((byte)1, 64).ToArray();
        File.WriteAllBytes(folder.AddFile("compte.png"), plain);
        var missing = new Dictionary<string, string> { ["Image192"] = Path.Combine(folder.FullPath, "absente.jpg") };

        Assert.Equal(plain, UserIdentity.ReadPhotoBytes(folder.FullPath, missing));
    }

    private static readonly Dictionary<string, string> NoRegistry = [];

    // Des fichiers vides nommés comme ceux de Windows, et les valeurs du registre qui les désignent.
    private static Dictionary<string, string> Sizes(TemporaryFolder folder, params int[] sizes) =>
        sizes.ToDictionary(size => $"Image{size}", size => folder.AddFile($"Image{size}.jpg"));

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
