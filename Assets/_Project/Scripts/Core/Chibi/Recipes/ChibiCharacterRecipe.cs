using System.Collections.Generic;

namespace RealmWardens.Core.Chibi
{
    /// <summary>Assembles the base parts of one race × build (Phase C1: body, head with eyes, one hair style).</summary>
    public static class ChibiCharacterRecipe
    {
        /// <summary>Whole-character budget (CharacterArt-Chibi 1.3).</summary>
        public const int TriangleBudget = 3000;
        /// <summary>Allowed difference between built head top and spec totalH.</summary>
        public const float HeightTolerance = 0.03f;

        public const string BodyId = "body";
        public const string HeadId = "head";

        public static List<ChibiPart> Build(ChibiBodySpec spec)
        {
            var ctx = new ChibiRecipeContext(spec);
            return new List<ChibiPart>
            {
                new ChibiPart(BodyId, ChibiBodyRecipe.Build(ctx), ChibiBodyRecipe.TriangleBudget),
                new ChibiPart(HeadId, ChibiHeadRecipe.Build(ctx), ChibiHeadRecipe.TriangleBudget),
                new ChibiPart(ChibiHairRecipe.ShortMessyId, ChibiHairRecipe.ShortMessy(ctx), ChibiHairRecipe.TriangleBudget),
            };
        }
    }
}
