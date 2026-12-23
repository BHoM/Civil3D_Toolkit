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

using BH.oM.Base.Attributes;

using Autodesk.AutoCAD.DatabaseServices;
using ADC = Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.DatabaseServices.Styles;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Finds a part family in a pipe network parts list by its name, and checks that Civil 3D can create parts from it. Records an error that explains why if it cannot be used.")]
        [Input("partsList", "Parts list to search.")]
        [Input("domain", "Whether to search the pipes or the structures of the list.")]
        [Input("name", "Name of the part family. Upper and lower case are treated as the same.")]
        [Input("transaction", "Open transaction, used to open the part families.")]
        [Output("family", "The part family, or null if it is not in the list or not in the catalogue that Civil 3D is set to.")]
        public static PartFamily PartFamily(this PartsList partsList, ADC.DomainType domain, string name, Transaction transaction)
        {
            if (partsList == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A parts list and a transaction are needed to find a part family.");
                return null;
            }

            string kind = domain == ADC.DomainType.Pipe ? "pipe" : "structure";
            List<PartFamily> families = partsList.GetPartFamilyIdsByDomain(domain).Cast<ObjectId>()
                .Select(x => (PartFamily)transaction.GetObject(x, OpenMode.ForRead))
                .ToList();

            PartFamily family = families.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (family == null)
            {
                string problem = string.IsNullOrWhiteSpace(name) ? $"A {kind} has no PartFamily." : $"There is no {kind} family '{name}' in parts list '{partsList.Name}'.";
                BH.Engine.Base.Compute.RecordError($"{problem} The {kind} families in the list are: {string.Join(", ", families.Select(x => x.Name))}.");
                return null;
            }

            //Civil 3D refuses, without saying why, to create a part that is not in its current catalogue. Null structures are not in any catalogue.
            if (family.PartType != ADC.PartType.StructNull && !PartsList.GetAvailablePartFamilies(domain).Any(x => string.Equals(x.GUID, family.GUID, StringComparison.OrdinalIgnoreCase)))
            {
                BH.Engine.Base.Compute.RecordError($"The {kind} family '{family.Name}' is in parts list '{partsList.Name}', but not in the {kind} catalogue that Civil 3D is set to, so Civil 3D cannot create it. " +
                    "Choose the catalogue that the parts list was made from, using Set Pipe Network Catalog in Civil 3D.");
                return null;
            }

            return family;
        }

        /***************************************************/
    }
}
