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
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices.Styles;

using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Finds a pipe network parts list in a Civil 3D drawing by its name. Records an error with the names available if there is no such list.")]
        [Input("civilDocument", "Civil 3D document of the drawing.")]
        [Input("name", "Name of the parts list. Upper and lower case are treated as the same.")]
        [Input("transaction", "Open transaction, used to open the parts lists.")]
        [Output("id", "Id of the parts list, or a null id if it is not in the drawing.")]
        public static ObjectId PartsListId(this CivilDocument civilDocument, string name, Transaction transaction)
        {
            if (civilDocument == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A Civil 3D drawing and a transaction are needed to find a parts list.");
                return ObjectId.Null;
            }

            List<string> available = new List<string>();
            foreach (ObjectId id in civilDocument.Styles.PartsListSet)
            {
                PartsList partsList = (PartsList)transaction.GetObject(id, OpenMode.ForRead);
                if (string.Equals(partsList.Name, name, StringComparison.OrdinalIgnoreCase))
                    return id;

                available.Add(partsList.Name);
            }

            string problem = string.IsNullOrWhiteSpace(name) ? "No parts list was given." : $"Parts list '{name}' is not in the drawing.";
            BH.Engine.Base.Compute.RecordError($"{problem} The drawing has: {string.Join(", ", available)}.");
            return ObjectId.Null;
        }

        /***************************************************/
    }
}
