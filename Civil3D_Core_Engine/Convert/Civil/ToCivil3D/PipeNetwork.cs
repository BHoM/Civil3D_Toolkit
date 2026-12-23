/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using BH.Engine.Adapters.Civil3D;
using BH.Engine.Geometry;
using BHC = BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Adapters.Civil3D.Fragments;
using BH.oM.Analytical.Elements;
using BH.oM.Base;
using BH.oM.Base.Attributes;
using BHG = BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;

using Autodesk.AutoCAD.DatabaseServices;
using ACG = Autodesk.AutoCAD.Geometry;
using ADC = Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.DatabaseServices.Styles;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Adds the pipes and structures of a BH.oM.Adapters.Civil3D.Elements.PipeNetwork to an empty Civil 3D Network, and connects them. " +
                     "The whole network is checked first, but Civil 3D can still refuse a part, so abort the transaction if this returns false. " +
                     "Records warnings for anything that Civil 3D stored differently from what was asked for.")]
        [Input("bhNetwork", "BH.oM.Adapters.Civil3D.Elements.PipeNetwork to convert, already in drawing units.")]
        [Input("c3dNetwork", "Empty Civil 3D Network, open for write, with its parts list already set.")]
        [Input("toSI", "Factor that converts drawing units to metres.")]
        [Input("transaction", "Open transaction, used to create and open the parts.")]
        [Output("success", "True if every pipe and structure was created.")]
        public static bool ToCivil3D(this BHC.PipeNetwork bhNetwork, ADC.Network c3dNetwork, double toSI, Transaction transaction)
        {
            if (bhNetwork == null || c3dNetwork == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot convert a null pipe network, or convert one without a Civil 3D network and a transaction.");
                return false;
            }

            //A structure listed twice is created once. As in Create.PipeNetwork, the position tells copies that share a BHoM_Guid apart.
            List<BHC.NetworkStructure> structures = bhNetwork.Structures?.Where(x => x != null)
                .GroupBy(x => new { x.BHoM_Guid, x.Position?.X, x.Position?.Y, x.Position?.Z })
                .Select(x => x.First())
                .ToList() ?? new List<BHC.NetworkStructure>();
            List<BHC.NetworkPipe> pipes = bhNetwork.Pipes?.Where(x => x != null).ToList() ?? new List<BHC.NetworkPipe>();
            List<BHC.NetworkStructure> starts = pipes.Select(x => MatchingStructure(x.Start, structures)).ToList();
            List<BHC.NetworkStructure> ends = pipes.Select(x => MatchingStructure(x.End, structures)).ToList();
            if (!IsValid(bhNetwork.Name, structures, pipes, starts, ends))
                return false;

            //All parts are looked up before the first one is created, so that everything missing is reported together
            PartsList partsList = (PartsList)transaction.GetObject(c3dNetwork.PartsListId, OpenMode.ForRead);
            Dictionary<string, ObjectId> found = new Dictionary<string, ObjectId>();
            List<ObjectId> structureSizes = structures.Select(x => FindPartSize(partsList, ADC.DomainType.Structure, x.PartFamily, x.PartSize, null, toSI, found, transaction)).ToList();
            List<ObjectId> pipeSizes = pipes.Select(x => FindPartSize(partsList, ADC.DomainType.Pipe, x.PartFamily, x.PartSize, x.Profile, toSI, found, transaction)).ToList();
            if (structureSizes.Concat(pipeSizes).Any(x => x.IsNull))
                return false;

            if (!string.IsNullOrEmpty(bhNetwork.Description))
                c3dNetwork.Description = bhNetwork.Description;

            Dictionary<BHC.NetworkStructure, ADC.Structure> c3dStructures = new Dictionary<BHC.NetworkStructure, ADC.Structure>();
            for (int i = 0; i < structures.Count; i++)
            {
                ADC.Structure c3dStructure = AddStructure(structures[i], c3dNetwork, structureSizes[i], transaction);
                if (c3dStructure == null)
                    return false;

                c3dStructures[structures[i]] = c3dStructure;
            }

            List<ADC.Pipe> c3dPipes = new List<ADC.Pipe>();
            for (int i = 0; i < pipes.Count; i++)
            {
                ADC.Pipe c3dPipe = AddPipe(pipes[i], c3dNetwork, pipeSizes[i], transaction);
                if (c3dPipe == null)
                    return false;

                if (starts[i] != null)
                    Connect(c3dPipe, ADC.ConnectorPositionType.Start, c3dStructures[starts[i]]);
                if (ends[i] != null)
                    Connect(c3dPipe, ADC.ConnectorPositionType.End, c3dStructures[ends[i]]);

                SetPipeEnds(c3dPipe, pipes[i].Centreline);
                c3dPipes.Add(c3dPipe);
            }

            List<ADC.Structure> createdStructures = structures.Select(x => c3dStructures[x]).ToList();
            SetNames(createdStructures, structures, "structures");
            SetNames(c3dPipes, pipes, "pipes");
            SetLayers(createdStructures, structures, transaction);
            SetLayers(c3dPipes, pipes, transaction);

            CheckStructures(createdStructures, structures, toSI);
            CheckPipes(c3dPipes, pipes, starts, ends, toSI);
            return true;
        }


        /***************************************************/
        /**** Private Methods - Checks Before Creating  ****/
        /***************************************************/

        //Finds the structure in the network that a pipe end refers to. The pipe end can be a copy, so it is matched by BHoM_Guid.
        //Structures made by copying one another share a BHoM_Guid too, so the nearest of those is used. Null if there is no match.
        private static BHC.NetworkStructure MatchingStructure(INode end, List<BHC.NetworkStructure> structures)
        {
            BHC.NetworkStructure structure = end as BHC.NetworkStructure;
            if (structure == null)
                return null;

            List<BHC.NetworkStructure> matches = structures.Where(x => x.BHoM_Guid == structure.BHoM_Guid).ToList();
            if (matches.Count < 2 || structure.Position == null)
                return matches.FirstOrDefault();

            return matches.OrderBy(x => x.Position == null ? double.MaxValue : x.Position.SquareDistance(structure.Position)).First();
        }

        /***************************************************/

        private static bool IsValid(string name, List<BHC.NetworkStructure> structures, List<BHC.NetworkPipe> pipes, List<BHC.NetworkStructure> starts, List<BHC.NetworkStructure> ends)
        {
            List<string> problems = new List<string>();
            if (structures.Count == 0 && pipes.Count == 0)
                problems.Add("it has no pipes or structures");

            List<string> noPosition = structures.Where(x => x.Position == null || !x.Position.IsValid()).Select(x => x.Name).ToList();
            if (noPosition.Count > 0)
                problems.Add($"structures without a Position: {Listed(noPosition)}");

            List<string> sumpAboveRim = structures.Where(x => x.Position != null && x.SumpLevel > x.Position.Z).Select(x => x.Name).ToList();
            if (sumpAboveRim.Count > 0)
                problems.Add($"structures with a SumpLevel above the rim level in their Position: {Listed(sumpAboveRim)}");

            List<string> noCentreline = pipes.Where(x => !IsValidCentreline(x.Centreline)).Select(x => x.Name).ToList();
            if (noCentreline.Count > 0)
                problems.Add($"pipes whose Centreline is not a Line or an Arc with some length: {Listed(noCentreline)}");

            List<string> unknownEnds = pipes.Where((x, i) => (x.Start != null && starts[i] == null) || (x.End != null && ends[i] == null)).Select(x => x.Name).ToList();
            if (unknownEnds.Count > 0)
                problems.Add($"pipes with a Start or End that is not in the network's Structures: {Listed(unknownEnds)}");

            if (problems.Count > 0)
                BH.Engine.Base.Compute.RecordError($"Pipe network '{name}' was not created. Problems found: {string.Join("; ", problems)}.");

            return problems.Count == 0;
        }

        /***************************************************/

        private static bool IsValidCentreline(BHG.ICurve centreline)
        {
            if (!(centreline is BHG.Line) && !(centreline is BHG.Arc))
                return false;

            BHG.Point start = centreline.IStartPoint();
            BHG.Point end = centreline.IEndPoint();
            return start != null && end != null && start.IsValid() && end.IsValid() && start.Distance(end) > BHG.Tolerance.Distance;
        }

        /***************************************************/

        //Null id if the part cannot be used. Each different part is looked up once, so one missing part gives one error however many pipes use it.
        private static ObjectId FindPartSize(PartsList partsList, ADC.DomainType domain, string familyName, string sizeName, IProfile profile, double toSI, Dictionary<string, ObjectId> found, Transaction transaction)
        {
            string bore = profile is TubeProfile tube ? $"{tube.Diameter - 2 * tube.Thickness:0.0000}" : profile is BoxProfile box ? $"{box.Width - 2 * box.Thickness:0.0000} x {box.Height - 2 * box.Thickness:0.0000}" : "";
            string key = string.Join("|", domain, familyName, sizeName, bore);
            if (!found.ContainsKey(key))
            {
                PartFamily family = partsList.PartFamily(domain, familyName, transaction);
                found[key] = family == null ? ObjectId.Null : family.PartSizeId(sizeName, profile, toSI, transaction);
            }

            return found[key];
        }


        /***************************************************/
        /**** Private Methods - Create                  ****/
        /***************************************************/

        private static ADC.Structure AddStructure(BHC.NetworkStructure structure, ADC.Network c3dNetwork, ObjectId sizeId, Transaction transaction)
        {
            //Civil 3D refuses a part by throwing, without saying which one, so that is added here. A size is owned by its family.
            ObjectId familyId = transaction.GetObject(sizeId, OpenMode.ForRead).OwnerId;
            ObjectId id = ObjectId.Null;
            try
            {
                c3dNetwork.AddStructure(familyId, sizeId, structure.Position.ToCivil3D(), structure.Orientation, ref id, false);
            }
            catch (Exception e)
            {
                BH.Engine.Base.Compute.RecordError($"Civil 3D could not create structure '{structure.Name}' ({structure.PartFamily}, {structure.PartSize}): {e.Message}");
                return null;
            }

            ADC.Structure c3dStructure = (ADC.Structure)transaction.GetObject(id, OpenMode.ForWrite);
            SetLevels(c3dStructure, structure);
            if (structure.StructureType != BHC.NetworkStructureType.Undefined)
                c3dStructure.StructureType = structure.StructureType.ToCivil3D();

            return c3dStructure;
        }

        /***************************************************/

        //Civil 3D rebuilds the structure each time a value is set, so values that are already right are left alone.
        private static void SetLevels(ADC.Structure c3dStructure, BHC.NetworkStructure structure)
        {
            if (c3dStructure.AutomaticRimSurfaceAdjustment)
                c3dStructure.AutomaticRimSurfaceAdjustment = false;

            if (Math.Abs(c3dStructure.RimElevation - structure.Position.Z) > BHG.Tolerance.Distance)
                c3dStructure.RimElevation = structure.Position.Z;

            if (double.IsNaN(structure.SumpLevel) || !HasSump(c3dStructure))
                return;

            if (c3dStructure.ControlSumpBy != ADC.StructureControlSumpType.ByElevation)
                c3dStructure.ControlSumpBy = ADC.StructureControlSumpType.ByElevation;

            if (Math.Abs(c3dStructure.SumpElevation - structure.SumpLevel) > BHG.Tolerance.Distance)
                c3dStructure.SumpElevation = structure.SumpLevel;
        }

        /***************************************************/

        private static ADC.Pipe AddPipe(BHC.NetworkPipe pipe, ADC.Network c3dNetwork, ObjectId sizeId, Transaction transaction)
        {
            ACG.Point3d start = pipe.Centreline.IStartPoint().ToCivil3D();
            ACG.Point3d end = pipe.Centreline.IEndPoint().ToCivil3D();

            ObjectId familyId = transaction.GetObject(sizeId, OpenMode.ForRead).OwnerId;
            ObjectId id = ObjectId.Null;
            try
            {
                if (pipe.Centreline is BHG.Arc)
                {
                    ACG.Point2d middle = pipe.Centreline.IPointAtParameter(0.5).ToCivil3D2d();
                    id = c3dNetwork.AddCurvePipe(familyId, sizeId, new ADC.PipeCurveGeometry(start, middle, end), false);
                }
                else
                    c3dNetwork.AddLinePipe(familyId, sizeId, new ACG.LineSegment3d(start, end), ref id, false);
            }
            catch (Exception e)
            {
                BH.Engine.Base.Compute.RecordError($"Civil 3D could not create pipe '{pipe.Name}' ({pipe.PartFamily}, {pipe.PartSize}): {e.Message}");
                return null;
            }

            return (ADC.Pipe)transaction.GetObject(id, OpenMode.ForWrite);
        }

        /***************************************************/

        //Civil 3D throws if it cannot connect a pipe, for example because it ends too far from the structure. Connecting from the
        //structure sometimes works where connecting from the pipe does not, so it is tried next. If both fail the pipe is still
        //usable, so it is kept, and CheckPipes reports every end that is not connected.
        private static void Connect(ADC.Pipe pipe, ADC.ConnectorPositionType position, ADC.Structure structure)
        {
            try
            {
                pipe.ConnectToStructure(position, structure.ObjectId, true);
            }
            catch (Exception)
            {
                try
                {
                    structure.ConnectToPipe(pipe.ObjectId, position);
                }
                catch (Exception)
                {
                }
            }
        }

        /***************************************************/

        private static void SetPipeEnds(ADC.Pipe c3dPipe, BHG.ICurve centreline)
        {
            ACG.Point3d start = centreline.IStartPoint().ToCivil3D();
            if (c3dPipe.StartPoint.DistanceTo(start) > BHG.Tolerance.Distance)
                c3dPipe.StartPoint = start;

            ACG.Point3d end = centreline.IEndPoint().ToCivil3D();
            if (c3dPipe.EndPoint.DistanceTo(end) > BHG.Tolerance.Distance)
                c3dPipe.EndPoint = end;
        }

        /***************************************************/

        //Names must be unique within the pipes, and within the structures, of a network, so a repeated one gets a number added.
        //Parts first get a temporary name, because the names Civil 3D gave them can be ones that are still to be used.
        //Parts without a name keep the one that Civil 3D gave them.
        private static void SetNames(IEnumerable<ADC.Part> c3dParts, IEnumerable<IBHoMObject> parts, string kind)
        {
            List<ADC.Part> created = c3dParts.ToList();
            List<string> names = parts.Select(x => x.Name).ToList();

            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < created.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i]))
                    used.Add(created[i].Name);
                else
                    created[i].Name = Guid.NewGuid().ToString();
            }

            List<string> numbered = new List<string>();
            for (int i = 0; i < created.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(names[i]))
                    continue;

                string name = names[i];
                int number = 2;
                while (!used.Add(name))
                    name = $"{names[i]} ({number++})";

                created[i].Name = name;
                if (name != names[i])
                    numbered.Add(name);
            }

            if (numbered.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"Names must be unique within a network, so these {kind} had a number added: {Listed(numbered)}.");
        }

        /***************************************************/

        //Parts go back onto the layer they were pulled from if the drawing has it. Otherwise they keep the layer from the drawing's Civil 3D settings.
        private static void SetLayers(IEnumerable<ADC.Part> c3dParts, IEnumerable<IBHoMObject> parts, Transaction transaction)
        {
            foreach (var pair in c3dParts.Zip(parts, (x, y) => new { Part = x, Layer = y.Fragments?.OfType<DrawingIdentifiers>().FirstOrDefault()?.Layer }))
            {
                if (string.IsNullOrWhiteSpace(pair.Layer))
                    continue;

                LayerTable layers = (LayerTable)transaction.GetObject(pair.Part.Database.LayerTableId, OpenMode.ForRead);
                if (layers.Has(pair.Layer))
                    pair.Part.LayerId = layers[pair.Layer];
            }
        }

        /***************************************************/


        /***************************************************/
        /**** Private Methods - Checks After Creating   ****/
        /***************************************************/

        //Civil 3D can change levels without an error, for example to keep the minimum height of a chamber or to
        //fit a headwall to its pipe, so they are read back.
        private static void CheckStructures(List<ADC.Structure> c3dStructures, List<BHC.NetworkStructure> structures, double toSI)
        {
            List<string> changed = new List<string>();
            for (int i = 0; i < structures.Count; i++)
            {
                //A null structure has no chamber, so Civil 3D always takes its levels from the pipes connected to it
                if (c3dStructures[i].PartType == ADC.PartType.StructNull)
                    continue;

                double rim = structures[i].Position.Z;
                double actualRim = c3dStructures[i].RimElevation;
                if (Math.Abs(actualRim - rim) * toSI > BHG.Tolerance.MacroDistance)
                    changed.Add($"{c3dStructures[i].Name} rim {rim * toSI:0.000} became {actualRim * toSI:0.000}");

                //Not reported if either is NaN, which means that there is no sump
                double sump = structures[i].SumpLevel;
                double actualSump = HasSump(c3dStructures[i]) ? c3dStructures[i].SumpElevation : double.NaN;
                if (Math.Abs(actualSump - sump) * toSI > BHG.Tolerance.MacroDistance)
                    changed.Add($"{c3dStructures[i].Name} sump {sump * toSI:0.000} became {actualSump * toSI:0.000}");
            }

            if (changed.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"Civil 3D changed these structure levels (in metres): {Listed(changed)}.");
        }

        /***************************************************/

        private static void CheckPipes(List<ADC.Pipe> c3dPipes, List<BHC.NetworkPipe> pipes, List<BHC.NetworkStructure> starts, List<BHC.NetworkStructure> ends, double toSI)
        {
            List<string> disconnected = new List<string>();
            List<string> moved = new List<string>();
            List<string> resized = new List<string>();

            for (int i = 0; i < pipes.Count; i++)
            {
                BHC.NetworkPipe actual = new BHC.NetworkPipe { Name = c3dPipes[i].Name, Centreline = PipeCentreline(c3dPipes[i]), Profile = PipeProfile(c3dPipes[i]) };

                if ((starts[i] != null && c3dPipes[i].StartStructureId.IsNull) || (ends[i] != null && c3dPipes[i].EndStructureId.IsNull))
                    disconnected.Add(actual.Name);

                if (new double[] { 0, 0.5, 1 }.Any(x => actual.Centreline.IPointAtParameter(x).Distance(pipes[i].Centreline.IPointAtParameter(x)) * toSI > BHG.Tolerance.MacroDistance))
                    moved.Add(actual.Name);

                if (HasBore(actual) && HasBore(pipes[i]) && Math.Abs(actual.BoreHeight() - pipes[i].BoreHeight()) * toSI > BHG.Tolerance.MacroDistance)
                    resized.Add($"{actual.Name} {pipes[i].BoreHeight() * toSI:0.000} became {actual.BoreHeight() * toSI:0.000}");
            }

            if (disconnected.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"Civil 3D did not connect both ends of these pipes: {Listed(disconnected)}.");
            if (moved.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"Civil 3D moved these pipes by more than 1 mm: {Listed(moved)}.");
            if (resized.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"The PartSize of these pipes has a different internal height from their Profile (in metres). The PartSize was used, so their inverts differ: {Listed(resized)}.");
        }

        /***************************************************/

        private static bool HasBore(BHC.NetworkPipe pipe)
        {
            return pipe.Profile is TubeProfile || pipe.Profile is BoxProfile;
        }

        /***************************************************/
    }
}
