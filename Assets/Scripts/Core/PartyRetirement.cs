using System.Collections.Generic;

namespace OverlayHeroes.Runtime
{
    public static class PartyRetirement
    {
        public static bool Retire<T>(ICollection<T> party, T actor)
        {
            return party != null && actor != null && party.Remove(actor);
        }
    }
}
