// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (C) 2021 SOSIEL Inc. All rights reserved.

using System;
using System.Collections.Generic;
using System.Linq;

using Landis.Extension.SOSIELHarvest.Algorithm;
using Landis.Library.UniversalCohorts;
using Landis.SpatialModeling;

namespace Landis.Extension.SOSIELHarvest.Models
{
    public class HarvestManager
    {
        private readonly Area _area;
        private readonly IEnumerable<Prescription> _prescriptions;
        private readonly ISiteVar<string> _harvestPrescriptionName;
        private readonly ISiteVar<SiteCohorts> _siteCohorts;

        private bool _isHarvestingFinished;
        private readonly Dictionary<Location, ActiveSite> _availableSites;

        /// <summary>
        /// Number of sites where some biomass was harvested.
        /// </summary>
        public int HarvestedSitesNumber { get; private set; }

        public HarvestManager(Area area, IEnumerable<Prescription> prescriptions,
            ISiteVar<string> harvestPrescriptionName, ISiteVar<SiteCohorts> siteCohorts)
        {
            _area = area;
            _prescriptions = prescriptions.ToList();
            _harvestPrescriptionName = harvestPrescriptionName;
            _siteCohorts = siteCohorts;
            _availableSites = area.GetActiveSites();
        }

        public int Harvest()
        {
            if (_isHarvestingFinished)
                throw new InvalidOperationException();

            if (!_prescriptions.Any())
                return 0;

            var harvested = new Dictionary<Prescription, int>();

            foreach (var prescription in _prescriptions)
                harvested[prescription] = 0;

            // Check the stands before anything is cut, so that harvesting does not change which ones qualify.
            var sitesInQualifyingStands = GetSitesInQualifyingStands();

            foreach (var availableSite in GetSitesByRandomWalk())
            {
                var harvestedAtSite = 0;
                foreach (var prescription in _prescriptions)
                {
                    var siteCohorts = _siteCohorts[availableSite];
                    if (sitesInQualifyingStands[prescription].Contains(availableSite.Location)
                        && prescription.CheckSiteToHarvest(siteCohorts))
                    {
                        if (IsTargetReached(prescription, harvested[prescription]))
                            continue;

                        _harvestPrescriptionName[availableSite] = prescription.Name;
                        var harvestedByPrescription = HarvestSite(prescription, availableSite, siteCohorts);
                        harvested[prescription] += harvestedByPrescription;
                        harvestedAtSite += harvestedByPrescription;
                    }
                }

                if (harvestedAtSite > 0)
                    HarvestedSitesNumber++;

                if (CheckIsLimitReached(harvested))
                    break;
            }

            _isHarvestingFinished = true;
            return harvested.Sum(pair => pair.Value);
        }

        private Dictionary<Prescription, HashSet<Location>> GetSitesInQualifyingStands()
        {
            var sites = _prescriptions.ToDictionary(p => p, p => new HashSet<Location>());
            foreach (var stand in _area.ManagementArea)
            {
                var standSites = stand.ToList();
                var standCohorts = standSites.Select(site => _siteCohorts[site]).ToList();
                foreach (var prescription in _prescriptions)
                {
                    if (prescription.CheckStandToHarvest(standCohorts))
                        sites[prescription].UnionWith(standSites.Select(site => site.Location));
                }
            }
            return sites;
        }

        private int HarvestSite(Prescription prescription, ActiveSite activeSite, ISiteCohorts siteCohorts)
        {
            int harvested = 0;
            foreach (var siteHarvestingRule in prescription.SiteHarvestingRules)
            {
                var disturbance = new Disturbance(activeSite, siteHarvestingRule);
                siteCohorts.ReduceOrKillCohorts(disturbance);
                harvested += disturbance.HarvestedBiomass;
            }
            return harvested;
        }

        /// <summary>
        /// Compares the biomass harvested, in g/m2 added up over the sites, with the target in metric tons.
        /// </summary>
        private static bool IsTargetReached(Prescription prescription, int harvested)
        {
            // 1 g/m2 is 0.01 metric tons per hectare, and the cell area is in hectares.
            return harvested / 100.0 * PlugIn.ModelCore.CellArea >= prescription.TargetHarvestSize;
        }

        private bool CheckIsLimitReached(Dictionary<Prescription, int> harvested)
        {
            foreach (var prescription in _prescriptions)
            {
                if (!IsTargetReached(prescription, harvested[prescription]))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Visits every active site of the management area once. The first site is selected at random. Each
        /// next site is selected at random among the unvisited sites that are nearest to the previous site:
        /// the adjacent ones or, if there are none, those on the closest surrounding ring that has any.
        /// </summary>
        private IEnumerable<ActiveSite> GetSitesByRandomWalk()
        {
            var unvisited = new HashSet<Location>(_availableSites.Keys);
            if (unvisited.Count == 0)
                yield break;

            var location = SelectRandom(_availableSites.Keys.ToList());
            while (true)
            {
                unvisited.Remove(location);
                yield return _availableSites[location];
                if (unvisited.Count == 0)
                    yield break;
                location = SelectRandom(GetNearestLocations(location, unvisited));
            }
        }

        private static Location SelectRandom(IReadOnlyList<Location> locations)
        {
            // Use the LANDIS-II generator, so that the scenario's random number seed controls the selection.
            var index = (int)(PlugIn.ModelCore.GenerateUniform() * locations.Count);
            return locations[Math.Min(index, locations.Count - 1)];
        }

        private static List<Location> GetNearestLocations(Location center, HashSet<Location> unvisited)
        {
            // Search ring by ring while that is cheaper than checking every unvisited site.
            var nearest = new List<Location>();
            var checkedCount = 0;
            for (var distance = 1; checkedCount + 8 * distance <= Math.Max(8, unvisited.Count); distance++)
            {
                foreach (var location in GetRing(center, distance))
                {
                    if (unvisited.Contains(location))
                        nearest.Add(location);
                }
                if (nearest.Count > 0)
                    return nearest;
                checkedCount += 8 * distance;
            }

            var minDistance = int.MaxValue;
            foreach (var location in unvisited)
            {
                var distance = Math.Max(
                    Math.Abs(location.Row - center.Row), Math.Abs(location.Column - center.Column));
                if (distance > minDistance)
                    continue;
                if (distance < minDistance)
                {
                    minDistance = distance;
                    nearest.Clear();
                }
                nearest.Add(location);
            }
            return nearest;
        }

        private static IEnumerable<Location> GetRing(Location center, int distance)
        {
            for (var row = center.Row - distance; row <= center.Row + distance; row++)
            {
                // Rows and columns are numbered from 1.
                if (row < 1)
                    continue;

                // The top and bottom rows of the ring are complete, the others have only the two end columns.
                var isFullRow = Math.Abs(row - center.Row) == distance;
                var step = isFullRow ? 1 : 2 * distance;
                for (var column = center.Column - distance; column <= center.Column + distance; column += step)
                {
                    if (column >= 1)
                        yield return new Location(row, column);
                }
            }
        }
    }
}
