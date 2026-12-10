using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

// Account names are case-insensitive. Store a random salt and a derived password hash per player.
static class Profile
{
    public static string Open(string user, string password, bool register)
    {
        if (user.Length < 3 || user.Length > 20 ||
            !user.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            throw new FormatException("Use 3-20 letters, numbers or underscores for the username.");
        if (password.Length < 8 || password.Length > 128)
            throw new FormatException("Use a password of 8-128 characters.");

        string folder = Path.Combine("profiles", "player_" + user.ToLowerInvariant());
        string path = Path.Combine(folder, "login.bin");
        if (register)
        {
            Directory.CreateDirectory(folder);
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] record = salt.Concat(Hash(password, salt)).ToArray();
            string temp = Path.Combine(folder, Guid.NewGuid() + ".tmp");
            try
            {
                File.WriteAllBytes(temp, record);
                File.Move(temp, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                throw new FormatException("That username is already registered.");
            }
            finally { File.Delete(temp); }
        }
        else
        {
            if (!File.Exists(path)) throw new FormatException("Username or password is incorrect.");
            byte[] record = File.ReadAllBytes(path);
            if (record.Length != 48) throw new FormatException("This profile's login file is damaged.");
            if (!CryptographicOperations.FixedTimeEquals(Hash(password, record[..16]), record[16..]))
                throw new FormatException("Username or password is incorrect.");
        }
        return folder;
    }

    static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);
}
