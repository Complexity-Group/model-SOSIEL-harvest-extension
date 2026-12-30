// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (C) 2021 SOSIEL Inc. All rights reserved.

using Landis.Core;
using Landis.Library.UniversalCohorts;
using Landis.SpatialModeling;
using Landis.Utilities;

namespace Landis.Extension.SOSIELHarvest.Models
{
    public class SiteHarvestingRule
    {
        public SiteHarvestingRule(string speciesName, int minAge, int maxAge, Percentage percentage)
        {
            SpeciesName = speciesName;
            MinAge = minAge;
            MaxAge = maxAge;
            Percentage = percentage;
        }

        public string SpeciesName { get; }
        public int MinAge { get; }
        public int MaxAge { get; }
        public Percentage Percentage { get; }
    }

    public class Disturbance : IDisturbance
    {
        private readonly SiteHarvestingRule _siteHarvestingRule;

        public ExtensionType Type { get; }
        public ActiveSite CurrentSite { get; }

        /// <summary>
        /// Biomass removed so far, in g/m2. The cohort library does not report it, so it is added up here.
        /// </summary>
        public int HarvestedBiomass { get; private set; }

        public Disturbance(ActiveSite currentSite, SiteHarvestingRule siteHarvestingRule)
        {
            Type = new ExtensionType("disturbance:harvest");
            _siteHarvestingRule = siteHarvestingRule;
            CurrentSite = currentSite;
        }

        /// <summary>
        /// Returns the fraction of the cohort's biomass to remove, from 0 to 1.
        /// </summary>
        public double ReduceOrKillMarkedCohort(ICohort cohort)
        {
            if (_siteHarvestingRule.SpeciesName.Equals(cohort.Species.Name) == false)
                return 0;

            if (cohort.Data.Age < _siteHarvestingRule.MinAge || cohort.Data.Age > _siteHarvestingRule.MaxAge)
                return 0;

            var fraction = (double) _siteHarvestingRule.Percentage;

            // The cohort library rounds the removed biomass down in the same way.
            var harvestedBiomass = (int) (fraction * cohort.Data.Biomass);
            if (harvestedBiomass <= 0)
                return 0;

            HarvestedBiomass += harvestedBiomass;
            return fraction;
        }
    }
}
