namespace RyfylkiSettlers.Data
{
    /// <summary>The numbers are saved in the world: never change them, and add new ones at the end.</summary>
    internal enum GuardDuty
    {
        /// <summary>Stands at the post and kills monsters in the town.</summary>
        Post = 0,

        /// <summary>Walks from place to place, and kills monsters in the town.</summary>
        Patrol = 1,

        /// <summary>Also goes after everything that attacks a settler, inside and outside the town.</summary>
        ProtectSettlers = 2,
    }
}
