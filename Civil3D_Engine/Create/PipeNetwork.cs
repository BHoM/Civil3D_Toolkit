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

using BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Analytical.Elements;
using BH.oM.Base.Attributes;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Engine.Adapters.Civil3D
{
    public static partial class Create
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Creates a pipe network from its pipes, collecting the structures at the pipe ends. A structure shared by several pipes is added once.")]
        [Input("pipes", "Pipes of the network. Pipes that meet must refer to the same structure.")]
        [Input("partsList", "Name of the Civil 3D parts list that the part families and sizes of the pipes and structures belong to.")]
        [Input("name", "Name of the network.")]
        [Output("network", "Pipe network made of the pipes and the structures at their ends.")]
        public static PipeNetwork PipeNetwork(List<NetworkPipe> pipes, string partsList = "", string name = "")
        {
            if (pipes == null || pipes.All(x => x == null))
            {
                BH.Engine.Base.Compute.RecordError("Cannot create a pipe network without pipes.");
                return null;
            }

            List<NetworkPipe> validPipes = pipes.Where(x => x != null).ToList();
            if (validPipes.Count < pipes.Count)
                BH.Engine.Base.Compute.RecordWarning($"{pipes.Count - validPipes.Count} null pipes were left out of the network.");

            List<INode> nodes = validPipes.SelectMany(x => new List<INode> { x.Start, x.End }).Where(x => x != null).ToList();
            if (nodes.Any(x => !(x is NetworkStructure)))
                BH.Engine.Base.Compute.RecordWarning("Some pipe ends are not of type NetworkStructure, so they were not added to the network's structures.");

            Dictionary<Guid, NetworkStructure> structures = new Dictionary<Guid, NetworkStructure>();
            foreach (NetworkStructure structure in nodes.OfType<NetworkStructure>())
            {
                if (!structures.ContainsKey(structure.BHoM_Guid))
                    structures.Add(structure.BHoM_Guid, structure);
            }

            return new PipeNetwork { Name = name, PartsList = partsList, Pipes = validPipes, Structures = structures.Values.ToList() };
        }

        /***************************************************/
    }
}
