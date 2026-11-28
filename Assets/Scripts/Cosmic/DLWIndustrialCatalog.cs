using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// P0 presentation catalog. This is deliberately not an inventory, recipe executor, price list,
    /// or source of authority; industrial state remains server-owned when that contract is introduced.
    /// </summary>
    internal static class DLWIndustrialCatalog
    {
        [Serializable] internal sealed class Resource
        {
            public string id, title, kind, sourceFamily, presentation;
            public int atomicNumber;
        }

        [Serializable] internal sealed class Component
        {
            public string id, title, stage, description;
            public string[] materialIds;
        }

        [Serializable] internal sealed class Blueprint
        {
            public string id, hullId, title, version, assemblySite, status;
            public string[] stages, componentIds;
        }

        [Serializable] internal sealed class BuildProfile
        {
            public string hullId, title, status, technologyTier;
            public TechnologyGate[] technologyGates;
            public ProductionProfessionRequirement[] productionProfessionRequirements;
        }

        [Serializable] internal sealed class TechnologyGate
        {
            public string id, title;
        }

        [Serializable] internal sealed class ProductionProfessionRequirement
        {
            public string skillId, title;
            public float minimumLevel;
        }

        [Serializable] private sealed class Catalog
        {
            public string version;
            public Resource[] resources;
            public Component[] components;
            public Blueprint[] blueprints;
            public BuildProfile[] buildProfiles;
        }

        private static Catalog catalog;

        internal static string Version => Load().version;
        internal static Blueprint Cruiser => FindBlueprint("military-cruiser");
        internal static BuildProfile ArkBuildProfile => FindBuildProfile("ark");

        internal static Resource FindResource(string id)
        {
            foreach (Resource resource in Load().resources)
                if (resource.id == id) return resource;
            return null;
        }

        internal static Component FindComponent(string id)
        {
            foreach (Component component in Load().components)
                if (component.id == id) return component;
            return null;
        }

        private static Blueprint FindBlueprint(string id)
        {
            foreach (Blueprint blueprint in Load().blueprints)
                if (blueprint.id == id) return blueprint;
            throw new InvalidOperationException("Industrial blueprint is missing: " + id);
        }

        private static BuildProfile FindBuildProfile(string hullId)
        {
            foreach (BuildProfile profile in Load().buildProfiles)
                if (profile.hullId == hullId) return profile;
            throw new InvalidOperationException("Industrial build profile is missing: " + hullId);
        }

        private static Catalog Load()
        {
            if (catalog != null) return catalog;
            TextAsset asset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/Industry/industrial-catalog");
            if (asset == null) throw new InvalidOperationException("Industrial presentation catalog is missing.");
            catalog = JsonUtility.FromJson<Catalog>(asset.text);
            Validate(catalog);
            return catalog;
        }

        private static void Validate(Catalog value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.version) ||
                value.resources == null || value.components == null || value.blueprints == null || value.buildProfiles == null)
                throw new InvalidOperationException("Industrial presentation catalog has no required collections.");
            ValidateIds(value.resources, resource => resource.id, "resource");
            ValidateIds(value.components, component => component.id, "component");
            ValidateIds(value.blueprints, blueprint => blueprint.id, "blueprint");
            ValidateIds(value.buildProfiles, profile => profile.hullId, "build profile hull");
            Blueprint cruiser = null;
            foreach (Blueprint blueprint in value.blueprints)
            {
                if (blueprint.id == "military-cruiser") cruiser = blueprint;
                if (string.IsNullOrWhiteSpace(blueprint.hullId) || blueprint.componentIds == null || blueprint.stages == null)
                    throw new InvalidOperationException("Industrial blueprint is incomplete: " + blueprint.id);
                foreach (string componentId in blueprint.componentIds)
                    if (Find(value.components, componentId) == null)
                        throw new InvalidOperationException("Blueprint " + blueprint.id + " references missing component " + componentId);
            }
            if (cruiser == null || cruiser.hullId != "cruiser")
                throw new InvalidOperationException("Industrial catalog must define the military cruiser blueprint.");
            foreach (Component component in value.components)
            {
                if (string.IsNullOrWhiteSpace(component.title) || component.materialIds == null || component.materialIds.Length == 0)
                    throw new InvalidOperationException("Industrial component is incomplete: " + component.id);
                foreach (string materialId in component.materialIds)
                    if (Find(value.resources, materialId) == null)
                        throw new InvalidOperationException("Component " + component.id + " references missing material " + materialId);
            }
            BuildProfile ark = null;
            foreach (BuildProfile profile in value.buildProfiles)
            {
                if (profile.hullId == "ark") ark = profile;
                if (string.IsNullOrWhiteSpace(profile.title) || string.IsNullOrWhiteSpace(profile.status) ||
                    string.IsNullOrWhiteSpace(profile.technologyTier) || profile.technologyGates == null ||
                    profile.productionProfessionRequirements == null)
                    throw new InvalidOperationException("Industrial build profile is incomplete: " + profile.hullId);
            }
            ValidateArk(ark);
        }

        private static void ValidateArk(BuildProfile ark)
        {
            if (ark == null || ark.status != "locked-apex-megaproject" || ark.technologyTier != "T6" ||
                ark.technologyGates.Length != 8 || ark.productionProfessionRequirements.Length != 10)
                throw new InvalidOperationException("Ark must remain a locked T6 apex megaproject.");
            string[] gateIds = { "mega-scale-hull-architecture", "superheavy-orbital-assembly", "high-density-energy-core",
                "capital-propulsion", "closed-loop-life-support", "deep-space-navigation-autonomy",
                "capital-defense-shield-distribution", "expeditionary-autonomous-manufacturing-repair" };
            for (int i = 0; i < gateIds.Length; i++)
                if (ark.technologyGates[i] == null || ark.technologyGates[i].id != gateIds[i] ||
                    string.IsNullOrWhiteSpace(ark.technologyGates[i].title))
                    throw new InvalidOperationException("Ark technology gate is invalid: " + gateIds[i]);
            string[] professionIds = { "shipbuilding", "energy", "materials", "manufacturing", "mechanics", "electronics",
                "orbital-assembly", "processing", "station-maintenance", "work-organization" };
            float[] levels = { 100f, 98f, 97f, 97f, 96f, 96f, 95f, 94f, 92f, 90f };
            for (int i = 0; i < professionIds.Length; i++)
                if (ark.productionProfessionRequirements[i] == null ||
                    ark.productionProfessionRequirements[i].skillId != professionIds[i] ||
                    ark.productionProfessionRequirements[i].minimumLevel != levels[i] ||
                    string.IsNullOrWhiteSpace(ark.productionProfessionRequirements[i].title))
                    throw new InvalidOperationException("Ark production profession is invalid: " + professionIds[i]);
        }

        private static T Find<T>(T[] values, string id) where T : class
        {
            foreach (T value in values)
            {
                string candidate = value is Resource resource ? resource.id : ((Component)(object)value).id;
                if (candidate == id) return value;
            }
            return null;
        }

        private static void ValidateIds<T>(T[] values, Func<T, string> id, string kind)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (T value in values)
            {
                string valueId = id(value);
                if (string.IsNullOrWhiteSpace(valueId) || !seen.Add(valueId))
                    throw new InvalidOperationException("Industrial " + kind + " ID is empty or duplicated: " + valueId);
            }
        }
    }
}
