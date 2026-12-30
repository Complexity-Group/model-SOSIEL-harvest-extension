// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (C) 2021 SOSIEL Inc. All rights reserved.

using System.Collections.Generic;
using System.Linq;

using Landis.Utilities;
using Landis.Library.UniversalCohorts;

namespace Landis.Extension.SOSIELHarvest.Models
{
    public class SiteSelectionRule
    {
        public SiteSelectionRule(string speciesName, int minAge, int maxAge, Percentage percentage)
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

        public bool CheckSite(SiteCohorts siteCohorts)
        {
            foreach (var siteCohort in siteCohorts)
            {
                foreach (var speciesCohort in siteCohort)
                {
                    if (speciesCohort.Species.Name.Equals(SpeciesName) && speciesCohort.Data.Age >= MinAge &&
                        speciesCohort.Data.Age <= MaxAge)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks that the required percentage of the stand's sites have the species in the age range,
        /// like the percentage of cells in the forest type table of Base Harvest.
        /// </summary>
        public bool CheckStand(IReadOnlyCollection<SiteCohorts> standCohorts)
        {
            // Allow for the rounding of percentages that are read as single-precision numbers.
            const double tolerance = 1e-6;
            var matchingSites = standCohorts.Count(CheckSite);
            return matchingSites >= standCohorts.Count * ((double)Percentage - tolerance);
        }
    }
}
