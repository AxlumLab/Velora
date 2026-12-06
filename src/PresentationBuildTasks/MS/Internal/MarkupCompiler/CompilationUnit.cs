// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace MS.Internal
{
    internal class CompilationUnit 
    {

        public CompilationUnit(string assemblyName, string language, string defaultNamespace, FileUnit[] fileList)
        {
            _assemblyName = assemblyName;
            _language = language;
            _fileList = fileList;
            _defaultNamespace = defaultNamespace;
        }



        internal bool Pass2
        {
            get { return _pass2; }
            set { _pass2 = value; }
        }

        public string AssemblyName
        {
            get { return _assemblyName; }
        }
        
        public string Language
        {
            get { return _language; }
        }

        public string SourcePath
        {
            get { return _sourcePath; }
            set { _sourcePath = value; }
        }
        
        public string DefaultNamespace
        {
            get { return _defaultNamespace; }
        }

        public FileUnit ApplicationFile
        {
            get { return _applicationFile; }
            set { _applicationFile = value; }
        }

        public FileUnit[] FileList
        {
            get { return _fileList; }
        }



        private bool                    _pass2 = false;
        private string                  _assemblyName = string.Empty;
        private string                  _language = string.Empty;
        private string                  _sourcePath = string.Empty;
        private string                  _defaultNamespace = string.Empty;
        private FileUnit                _applicationFile = FileUnit.Empty;
        private FileUnit[]              _fileList = null;

    }


    internal delegate void MarkupErrorEventHandler(Object sender, MarkupErrorEventArgs e);

    internal class MarkupErrorEventArgs : EventArgs
    {

        internal MarkupErrorEventArgs(Exception e, int lineNum, int linePos, string fileName)
        {
            _e = e;
            _lineNum = lineNum;
            _linePos = linePos;
            _fileName = fileName;
        }



        public Exception Exception
        {
            get { return _e; }
        }
        
        public int LineNumber
        {
            get { return _lineNum; }
        }
        
        public int LinePosition
        {
            get { return _linePos; }
        }

        public string FileName
        {
            get { return _fileName; }
        }



        private int _lineNum;
        private int _linePos;
        private Exception _e;
        private string _fileName;


    }




    internal delegate void SourceFileResolveEventHandler(Object sender, SourceFileResolveEventArgs e);

    internal class SourceFileResolveEventArgs: EventArgs
    {

        internal SourceFileResolveEventArgs(FileUnit file)
        {
            _sourceFileInfo = new SourceFileInfo(file);
        }



        //
        // FileInfo 
        //
        internal SourceFileInfo SourceFileInfo
        {
            get { return _sourceFileInfo; }
        }



        private SourceFileInfo _sourceFileInfo;


    }




    // <summary>
    // Reference Assembly
    // Passed by CodeGenertation Task.
    // Consumed by Parser.
    // </summary>
    internal class ReferenceAssembly : MarshalByRefObject
    {
        // <summary>
        // Constructor
        // </summary>
        internal ReferenceAssembly()
        {
            _path = null;
            _assemblyName = null;
        }
        // <summary>
        // Constructor
        // </summary>
        // <param name="path"></param>
        // <param name="assemblyname"></param>
        internal ReferenceAssembly(string path, string assemblyname)
        {
            Path = path;
            AssemblyName = assemblyname;
        }



        // <summary>
        // The path for the assembly.
        // The path must end with "\", but not include any Assembly Name.
        // </summary>
        // <value></value>
        internal string Path
        {
            get { return _path; }
            set { _path = value; }
        }

        // <summary>
        // AssemblyName without any Extension part.
        // </summary>
        // <value></value>
        internal string AssemblyName
        {
            get { return _assemblyName; }
            set { _assemblyName = value;}
        }        



        private string _path;
        private string _assemblyName;


    }

}
