// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (C) 2021 SOSIEL Inc. All rights reserved.

using System.Collections.Generic;
using System.Linq;

using Landis.Library.HarvestManagement;
using Landis.SpatialModeling;

using SOSIEL.Entities;

namespace Landis.Extension.SOSIELHarvest.Algorithm
{
    public class Area : IDataSet
    {
        private readonly List<ActiveSite> _sites;

        public string Name { get; private set; }

        public List<string> AssignedAgents { get; set; }

        public ManagementArea ManagementArea { get; private set; }

        public Area()
        {
            AssignedAgents = new List<string>();
            _sites = new List<ActiveSite>();
        }

        public void Initialize(ManagementArea managementArea)
        {
            Name = managementArea.MapCode.ToString();
            ManagementArea = managementArea;
            foreach (var stand in ManagementArea)
            {
                foreach (var activeSite in stand)
                    _sites.Add(activeSite);
            }
        }

        public Dictionary<Location, ActiveSite> GetActiveSites()
        {
            return _sites.ToDictionary(site => site.Location, site => site);
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
