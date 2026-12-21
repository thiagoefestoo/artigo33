using System;

namespace Artigo33
{
    public sealed class ApiException : Exception
    {
        public long Status { get; }
        public ApiException(long status, string message) : base(message) { Status = status; }
    }

    [Serializable] internal sealed class ApiError { public string message; }
    [Serializable] public sealed class TokenResponse { public string accessToken; public string refreshToken; public int expiresIn; }
    [Serializable] public sealed class AccountProfile
    {
        public string id;
        public string email;
        public string username;
        public string status;
        public string createdAt;
        public string selectedCharacterId;
    }
    [Serializable] public sealed class Appearance
    {
        public int body;
        public int hair;
        public string outfitColor = "#395A79";
    }
    [Serializable] public sealed class CharacterData
    {
        public string id;
        public string name;
        public Appearance appearance;
        public int appearanceVersion;
        public int hp, maxHp, hpVersion;
        public int level;
        public int reputation;
    }
    [Serializable] internal sealed class CharacterList { public CharacterData[] items; }
    [Serializable] public sealed class ProgressionData { public int level, currentXp, totalXp, xpToNextLevel; }
    [Serializable] public sealed class WalletData { public int money; }
}
