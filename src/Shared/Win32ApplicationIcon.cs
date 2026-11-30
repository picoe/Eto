#nullable enable
using System.Runtime.InteropServices;

namespace Eto;

/// <summary>
/// Reads the icon embedded in the running executable (its ApplicationIcon), as Windows shows it for the app.
/// </summary>
static class Win32ApplicationIcon
{
	static readonly IntPtr RT_ICON = (IntPtr)3;
	static readonly IntPtr RT_GROUP_ICON = (IntPtr)14;

	/// <summary>Gets the executable's first icon as the contents of an .ico file, or null when it has none.</summary>
	public static byte[]? GetIcoData()
	{
		try
		{
			var module = GetModuleHandle(null);
			if (module == IntPtr.Zero)
				return null;

			// Windows uses the first icon group as the application's icon
			IntPtr groupName = IntPtr.Zero;
			string? groupString = null;
			EnumResourceNames(module, RT_GROUP_ICON, (h, type, name, param) =>
			{
				// a string name is only valid during the callback
				if (((long)name >> 16) == 0)
					groupName = name;
				else
					groupString = Marshal.PtrToStringUni(name);
				return false;
			}, IntPtr.Zero);

			var group = groupString != null ? LoadResourceData(module, groupString, RT_GROUP_ICON) : LoadResourceData(module, groupName, RT_GROUP_ICON);
			if (group == null || group.Length < 6)
				return null;

			// the group lists each image as a resource id, where an .ico file has its offset in the file instead
			const int groupEntrySize = 14;
			const int fileEntrySize = 16;
			var count = BitConverter.ToUInt16(group, 4);
			var images = new byte[count][];
			for (int i = 0; i < count; i++)
			{
				var id = BitConverter.ToUInt16(group, 6 + i * groupEntrySize + 12);
				images[i] = LoadResourceData(module, (IntPtr)id, RT_ICON) ?? Array.Empty<byte>();
			}

			using var stream = new MemoryStream();
			var writer = new BinaryWriter(stream);
			writer.Write(group, 0, 6);
			var offset = 6 + count * fileEntrySize;
			for (int i = 0; i < count; i++)
			{
				writer.Write(group, 6 + i * groupEntrySize, 8);
				writer.Write(images[i].Length);
				writer.Write(offset);
				offset += images[i].Length;
			}
			foreach (var image in images)
				writer.Write(image);
			writer.Flush();
			return stream.ToArray();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Could not read the application icon: {ex}");
			return null;
		}
	}

	static byte[]? LoadResourceData(IntPtr module, IntPtr name, IntPtr type) => ReadResource(module, FindResource(module, name, type));

	static byte[]? LoadResourceData(IntPtr module, string name, IntPtr type) => ReadResource(module, FindResource(module, name, type));

	static byte[]? ReadResource(IntPtr module, IntPtr resource)
	{
		if (resource == IntPtr.Zero)
			return null;
		var size = SizeofResource(module, resource);
		var data = LockResource(LoadResource(module, resource));
		if (size == 0 || data == IntPtr.Zero)
			return null;
		var bytes = new byte[size];
		Marshal.Copy(data, bytes, 0, (int)size);
		return bytes;
	}

	delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpType, IntPtr lpName, IntPtr lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern IntPtr GetModuleHandle(string? lpModuleName);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern bool EnumResourceNames(IntPtr hModule, IntPtr lpType, EnumResNameProc lpEnumFunc, IntPtr lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern IntPtr FindResource(IntPtr hModule, IntPtr lpName, IntPtr lpType);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern IntPtr FindResource(IntPtr hModule, string lpName, IntPtr lpType);

	[DllImport("kernel32.dll")]
	static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

	[DllImport("kernel32.dll")]
	static extern IntPtr LockResource(IntPtr hResData);

	[DllImport("kernel32.dll")]
	static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);
}
