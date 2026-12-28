DEV-ONLY TOOLING (Unity ignores this folder because its name ends in "~")

CompileCheck/Runtime   builds Assets/SnpfDarts/Scripts against hand-written UnityEngine/VRChat/UdonSharp stubs
CompileCheck/Editor    builds Scripts + Editor scripts against stubs (UnityEditor, UI, TMP, UdonSharp editor)
ApiDump + dump/        reflection dump of the VRChat SDK DLLs that the stub signatures were copied from

Run (needs a .NET SDK, no Unity):  cd CompileCheck/Editor && dotnet build -nologo
A clean result only proves the scripts are consistent with each other and with the stubs. The real
Unity / UdonSharp compile happens in Unity (menu "Snpf Darts > 1. Create U# Program Assets and Compile").
Safe to delete this whole folder; nothing in Assets depends on it.
