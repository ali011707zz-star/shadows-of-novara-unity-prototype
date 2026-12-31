using Novara.CityData;

namespace Novara.CityValidator
{
    public static class CityValidatorRunner
    {
        public static ValidationReport ValidateAll(
            CityManifestDto manifest,
            CityChunkDto[] chunks,
            PedestrianPathsDto pedPaths = null,
            string scope = "VerticalSlice_500m")
        {
            var report = new ValidationReport { scope = scope };
            CityDataLevel1Validator.Run(manifest, chunks, report);
            CityGeometryLevel2Validator.Run(manifest, chunks, pedPaths, report);
            return report;
        }
    }
}
