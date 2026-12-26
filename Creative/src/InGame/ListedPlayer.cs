namespace RyfylkiCreative.InGame
{
    /// <summary>A row in the white list window.</summary>
    internal sealed class ListedPlayer
    {
        public ListedPlayer(string id, string name, bool isAllowed)
        {
            Id = id;
            Name = name;
            IsAllowed = isAllowed;
        }

        public string Id { get; }

        /// <summary>Empty when the player is not on the server now.</summary>
        public string Name { get; }

        public bool IsAllowed { get; }

        public static ListedPlayer Read(ZPackage package) => new ListedPlayer(package.ReadString(), package.ReadString(), package.ReadBool());

        public void Write(ZPackage package)
        {
            package.Write(Id);
            package.Write(Name);
            package.Write(IsAllowed);
        }
    }
}
