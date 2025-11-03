using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace MortalGlory2_RangeFinder
{
    public interface IResourceSource
    {
        public Stream Load(string id);
        public bool TryGetFileName(string id, out string name);
    }

    abstract public class Source : IResourceSource
    {

        public abstract Stream Load(string id);
        public abstract bool TryGetFileName(string id, out string name);


        public static string LegalizeFileName(string fileName)
        {
            string illegalCharsPattern = @"[\|\>\<:""\?\*]";
            Regex regex = new Regex(illegalCharsPattern);
            string validFileName = regex.Replace(fileName, "");
            return validFileName;
        }

        public static string AddExtension(string name, string extension)
        {
            if (!name.EndsWith(extension))
            {
                return name + extension;
            }
            return name;
        }
    }

        public class EmbeddedSource : Source
    {
        Assembly assembly;

        //ResourceManager resourceManager;

        public EmbeddedSource(Assembly assembly)
        {
            this.assembly = assembly;

        }


        public override bool TryGetFileName(string id, out string name)
        {
            id = LegalizeFileName(id);
            name = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("." + id)); // omega smart
            return name != null;
        }


        public override Stream Load(string id)
        {

            TryGetFileName(id, out var fullName);

            if (fullName == null)
            {
                return null;
            }

            return assembly.GetManifestResourceStream(fullName);
        }


    }
}
