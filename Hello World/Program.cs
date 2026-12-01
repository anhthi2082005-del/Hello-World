using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System.Collections;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;

namespace Hello_World
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Program : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            Transaction trans = new Transaction(doc);
            trans.Start("instance binding");

            //create new parameter file (sửa đường dẫn hợp lệ, không có dấu cách sau C:)
            string filePath = @"C:\ShareParameter.txt";
            if (!File.Exists(filePath))
            {
                FileStream fileStream = File.Create(filePath);
                fileStream.Close();
            }

            //bind the file to BIM model
            doc.Application.SharedParametersFilename = filePath;
            DefinitionFile defFile = doc.Application.OpenSharedParameterFile();
            bool bindResult = SetNewParameterToTypeWall(uidoc.Application, defFile);

            //call the method to add new parameter
            if (bindResult == true)
                MessageBox.Show("Successfully add the new parameter \"Note\"  by instance binding!");

            trans.Commit();
            return Result.Succeeded;
        }

        public bool SetNewParameterToTypeWall(UIApplication app, DefinitionFile myDefinitionFile)
        {
            // Create a new group in the shared parameters file (lấy nếu đã có, chưa có thì tạo mới)
            DefinitionGroups myGroups = myDefinitionFile.Groups;
            DefinitionGroup myGroup = myGroups.get_Item("Revit API Course") ?? myGroups.Create("Revit API Course");

            // Create a type definition (lấy nếu đã có, chưa có thì tạo mới)
            Definition myDefinition_CompanyName = myGroup.Definitions.get_Item("Note");
            if (myDefinition_CompanyName == null)
            {
                ExternalDefinitionCreationOptions option = new ExternalDefinitionCreationOptions("Note", SpecTypeId.String.Text);
                myDefinition_CompanyName = myGroup.Definitions.Create(option);
            }

            // Create a category set and insert category of wall to it
            CategorySet myCategories = app.Application.Create.NewCategorySet();

            // Use BuiltInCategory to get category of wall
            Category myCategory = Category.GetCategory(app.ActiveUIDocument.Document, BuiltInCategory.OST_Walls);
            myCategories.Insert(myCategory); //add wall into the group. Of course, you can add multiple categories

            InstanceBinding instanceBinding = app.Application.Create.NewInstanceBinding(myCategories);

            // Get the BingdingMap of current document.
            BindingMap bindingMap = app.ActiveUIDocument.Document.ParameterBindings;

            //Bind the definitions to the document
            if (bindingMap.Contains(myDefinition_CompanyName))
                return bindingMap.ReInsert(myDefinition_CompanyName, instanceBinding, GroupTypeId.Text);

            bool typeBindOK = bindingMap.Insert(myDefinition_CompanyName, instanceBinding, GroupTypeId.Text);
            return typeBindOK;
        }
    }
}