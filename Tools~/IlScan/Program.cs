using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;

// Dev-only: prints the calls/strings of every method whose IL loads a string containing the needle.
internal static class Program
{
    private static readonly Dictionary<short, OpCode> Ops = new Dictionary<short, OpCode>();

    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("usage: IlScan <dll> <needle> [more needles]");
            return 1;
        }
        foreach (FieldInfo f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            OpCode oc = (OpCode)f.GetValue(null);
            Ops[oc.Value] = oc;
        }
        string[] needles = args.Skip(1).ToArray();
        using (var fs = System.IO.File.OpenRead(args[0]))
        using (var pe = new PEReader(fs))
        {
            MetadataReader md = pe.GetMetadataReader();
            foreach (MethodDefinitionHandle mh in md.MethodDefinitions)
            {
                MethodDefinition m = md.GetMethodDefinition(mh);
                if (m.RelativeVirtualAddress == 0) continue;
                byte[] il = pe.GetMethodBody(m.RelativeVirtualAddress).GetILBytes();
                List<string> lines = Scan(md, il);
                bool nameHit = needles.Any(n => md.GetString(m.Name).Contains(n, StringComparison.OrdinalIgnoreCase));
                if (!nameHit && !lines.Any(l => needles.Any(n => l.Contains(n, StringComparison.OrdinalIgnoreCase)))) continue;
                TypeDefinition t = md.GetTypeDefinition(m.GetDeclaringType());
                Console.WriteLine("=== " + md.GetString(t.Namespace) + "." + md.GetString(t.Name) + "::" + md.GetString(m.Name));
                foreach (string l in lines) Console.WriteLine("   " + l);
            }
        }
        return 0;
    }

    private static List<string> Scan(MetadataReader md, byte[] il)
    {
        List<string> result = new List<string>();
        int i = 0;
        while (i < il.Length)
        {
            short code = il[i++];
            if (code == 0xFE) code = (short)(0xFE00 | il[i++]);
            if (!Ops.TryGetValue(code, out OpCode oc)) break;
            int size;
            switch (oc.OperandType)
            {
                case OperandType.InlineNone: size = 0; break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar: size = 1; break;
                case OperandType.InlineVar: size = 2; break;
                case OperandType.InlineI8:
                case OperandType.InlineR: size = 8; break;
                case OperandType.InlineSwitch:
                    int n = BitConverter.ToInt32(il, i);
                    size = 4 + 4 * n;
                    break;
                default: size = 4; break;
            }
            if (size == 4 || oc.OperandType == OperandType.InlineSwitch)
            {
                int token = BitConverter.ToInt32(il, i);
                if (oc == OpCodes.Ldstr)
                {
                    result.Add("ldstr \"" + md.GetUserString(MetadataTokens.UserStringHandle(token & 0x00FFFFFF)) + "\"");
                }
                else if (oc == OpCodes.Call || oc == OpCodes.Callvirt || oc == OpCodes.Newobj)
                {
                    result.Add(oc.Name + " " + Describe(md, token));
                }
            }
            i += size;
        }
        return result;
    }

    private static string Describe(MetadataReader md, int token)
    {
        EntityHandle h = MetadataTokens.EntityHandle(token);
        try
        {
            if (h.Kind == HandleKind.MemberReference)
            {
                MemberReference mr = md.GetMemberReference((MemberReferenceHandle)h);
                return TypeName(md, mr.Parent) + "::" + md.GetString(mr.Name);
            }
            if (h.Kind == HandleKind.MethodDefinition)
            {
                MethodDefinition md2 = md.GetMethodDefinition((MethodDefinitionHandle)h);
                TypeDefinition td = md.GetTypeDefinition(md2.GetDeclaringType());
                return md.GetString(td.Name) + "::" + md.GetString(md2.Name);
            }
            if (h.Kind == HandleKind.MethodSpecification)
            {
                MethodSpecification ms = md.GetMethodSpecification((MethodSpecificationHandle)h);
                return Describe(md, MetadataTokens.GetToken(ms.Method)) + "<>";
            }
        }
        catch (Exception e)
        {
            return "?" + e.Message;
        }
        return "token " + token.ToString("X8");
    }

    private static string TypeName(MetadataReader md, EntityHandle parent)
    {
        if (parent.Kind == HandleKind.TypeReference)
        {
            TypeReference tr = md.GetTypeReference((TypeReferenceHandle)parent);
            return md.GetString(tr.Namespace) + "." + md.GetString(tr.Name);
        }
        if (parent.Kind == HandleKind.TypeDefinition)
        {
            TypeDefinition td = md.GetTypeDefinition((TypeDefinitionHandle)parent);
            return md.GetString(td.Namespace) + "." + md.GetString(td.Name);
        }
        if (parent.Kind == HandleKind.TypeSpecification) return "TypeSpec";
        return parent.Kind.ToString();
    }
}
