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

using BHC = BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Base.Attributes;

using Autodesk.AutoCAD.DatabaseServices;
using ADC = Autodesk.Civil.DatabaseServices;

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

        [Description("Converts a Civil 3D gravity pipe Network to BH.oM.Adapters.Civil3D.Elements.PipeNetwork, in drawing units, with its pipes, structures and connections. " +
                     "Pipes that meet refer to the same NetworkStructure object.")]
        [Input("c3dNetwork", "A Civil 3D Network to convert.")]
        [Input("transaction", "Open transaction, used to open the network's pipes and structures.")]
        [Output("network", "The converted BH.oM.Adapters.Civil3D.Elements.PipeNetwork.")]
        public static BHC.PipeNetwork FromCivil3D(this ADC.Network c3dNetwork, Transaction transaction)
        {
            if (c3dNetwork == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A network and a transaction are needed to convert a Civil 3D pipe network.");
                return null;
            }

            //A network keeps the ids of deleted parts, and opening one of those fails
            Dictionary<ObjectId, BHC.NetworkStructure> structures = new Dictionary<ObjectId, BHC.NetworkStructure>();
            foreach (ObjectId id in c3dNetwork.GetStructureIds().Cast<ObjectId>().Where(x => !x.IsErased))
            {
                ADC.Structure c3dStructure = (ADC.Structure)transaction.GetObject(id, OpenMode.ForRead);
                BHC.NetworkStructure structure = c3dStructure.FromCivil3D(transaction);
                structure.SetIdentifiers(c3dStructure);
                structures[id] = structure;
            }

            List<BHC.NetworkPipe> pipes = new List<BHC.NetworkPipe>();
            foreach (ObjectId id in c3dNetwork.GetPipeIds().Cast<ObjectId>().Where(x => !x.IsErased))
            {
                ADC.Pipe c3dPipe = (ADC.Pipe)transaction.GetObject(id, OpenMode.ForRead);
                BHC.NetworkPipe pipe = c3dPipe.FromCivil3D(transaction);
                pipe.Start = structures.TryGetValue(c3dPipe.StartStructureId, out BHC.NetworkStructure start) ? start : null;
                pipe.End = structures.TryGetValue(c3dPipe.EndStructureId, out BHC.NetworkStructure end) ? end : null;
                pipe.SetIdentifiers(c3dPipe);
                pipes.Add(pipe);
            }

            List<string> noProfile = pipes.Where(x => x.Profile == null).Select(x => x.Name).ToList();
            if (noProfile.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"These pipes of network {c3dNetwork.Name} have no Profile, because they are not round or rectangular, or have no wall thickness: {Listed(noProfile)}. Their part names are kept, so they can still be pushed.");

            return new BHC.PipeNetwork
            {
                Name = c3dNetwork.Name,
                Description = c3dNetwork.Description ?? "",
                PartsList = c3dNetwork.PartsListName ?? "",
                Pipes = pipes,
                Structures = structures.Values.ToList()
            };
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        //Joins names for a message, up to a readable number of them.
        private static string Listed(List<string> names)
        {
            string listed = string.Join(", ", names.Take(10).Select(x => string.IsNullOrWhiteSpace(x) ? "(no name)" : x));
            return names.Count > 10 ? $"{listed} and {names.Count - 10} more" : listed;
        }

        /***************************************************/
    }
}
