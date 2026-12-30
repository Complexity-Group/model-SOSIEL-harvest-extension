// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (C) 2021 SOSIEL Inc. All rights reserved.

using Landis.Library.UniversalCohorts;
using Landis.SpatialModeling;

namespace Landis.Extension.SOSIELHarvest
{
    public static class SiteVars
    {
        private static ISiteVar<SiteCohorts> _cohorts;

        public static void Initialize()
        {

            _cohorts = PlugIn.ModelCore.GetSiteVar<SiteCohorts>("Succession.UniversalCohorts");
            //if (_cohorts == null)
            //{
            //    throw new System.ApplicationException(
            //        "Biomass cohorts not found. Please double-check that this extension" +
            //        " is compatible with your chosen succession extension.");
            //}
        }

        /// <summary>
        /// Cohorts at each site. Available in every mode, unlike BiomassHarvest.SiteVars.Cohorts,
        /// which is only set when Biomass Harvest is running (Mode 2).
        /// </summary>
        public static ISiteVar<SiteCohorts> Cohorts { get => _cohorts; }
    }
}
