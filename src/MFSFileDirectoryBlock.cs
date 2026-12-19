using System.Buffers.Binary;
using System.Diagnostics;
using MfsReader.Utilities;

namespace MfsReader;

/// <summary>
/// Represents a file directory block in an MFS volume.
/// </summary>
public struct MfsFileDirectoryBlock
{
    /// <summary>
    /// Gets the minimum size of a file directory block, in bytes.
    /// </summary>
    public const int MinSize = 51;

    /// <summary>
    /// Gets the flags of the file directory block.
    /// </summary>
    public MfsFileDirectoryBlockFlags Flags { get; }

    /// <summary>
    /// Gets the version number of the file directory block. This is 0 on volumes
    /// written by the Mac OS; other values are preserved but not interpreted.
    /// </summary>
    public byte Version { get; }

    /// <summary>
    /// Gets the file type.
    /// </summary>
    public String4 FileType { get; }

    /// <summary>
    /// Gets the file creator.
    /// </summary>
    public String4 Creator { get; }

    /// <summary>
    /// Gets the Finder flags.
    /// </summary>
    public ushort FinderFlags { get; }

    /// <summary>
    /// Gets the horizontal coordinate of the file's icon in its window.
    /// </summary>
    public short ParentLocationX { get; }

    /// <summary>
    /// Gets the vertical coordinate of the file's icon in its window.
    /// </summary>
    public short ParentLocationY { get; }

    /// <summary>
    /// Gets the folder number.
    /// </summary>
    public short FolderNumber { get; }

    /// <summary>
    /// Gets the file number.
    /// </summary>
    public uint FileNumber { get; }

    /// <summary>
    /// Gets the first allocation block of the data fork.
    /// </summary>
    public ushort DataForkAllocationBlock { get; }

    /// <summary>
    /// Gets the size of the data fork in bytes.
    /// </summary>
    public uint DataForkSize { get; }

    /// <summary>
    /// Gets the allocated size of the data fork in bytes.
    /// </summary>
    public uint DataForkAllocatedSize { get; }

    /// <summary>
    /// Gets the first allocation block of the resource fork.
    /// </summary>
    public ushort ResourceForkAllocationBlock { get; }

    /// <summary>
    /// Gets the size of the resource fork in bytes.
    /// </summary>
    public uint ResourceForkSize { get; }

    /// <summary>
    /// Gets the allocated size of the resource fork in bytes.
    /// </summary>
    public uint ResourceForkAllocatedSize { get; }

    /// <summary>
    /// Gets the creation date of the file.
    /// </summary>
    public MfsTimestamp CreationDate { get; }

    /// <summary>
    /// Gets the last modification date of the file.
    /// </summary>
    public MfsTimestamp LastModificationDate { get; }

    /// <summary>
    /// Gets the name of the file.
    /// </summary>
    public String255 Name { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MfsFileDirectoryBlock"/> struct.
    /// </summary>
    /// <param name="data">The span containing the file directory block data.</param>
    /// <param name="bytesRead">The number of bytes read from the span.</param>
    public MfsFileDirectoryBlock(ReadOnlySpan<byte> data, out int bytesRead)
    {
        if (data.Length < MinSize)
        {
            throw new ArgumentException("Data span is too small to contain a valid MFS file directory block.", nameof(data));
        }

        int offset = 0;

        // fIFIags (byte) bit 7 = 1 if entry used; bit 0 = 1 if file locked
        // Flags. Bit 7 is always set in a directory entry; when clear,
        // it indicates empty space with no further directory entries
        // in this block. Bit 0 is set if the file is locked. Other
        // bits are unknown.
        Flags = (MfsFileDirectoryBlockFlags)data[offset];
        offset += 1;

        // fITyp (byte) version number
        // Version. Always 0x00 on volumes written by the Mac OS, but it is a
        // hint rather than a format discriminator, so other values are
        // surfaced through the Version property instead of rejecting the entry.
        Version = data[offset];
        offset += 1;

        // flUsrWds (16 bytes) information used by the Finder
        // File type. This is often (but not always) a readable 4-character string.
        // When the type is unknown, it should be set to 0x3F3F3F3F.
        FileType = new String4(data.Slice(offset, String4.Size));
        offset += String4.Size;

        // File creator. This is often (but not always) a readable 4-character string.
        // When the appropriate application to open the file is unknown, it should be set to 0x3F3F3F3F.
        Creator = new String4(data.Slice(offset, String4.Size));
        offset += String4.Size;

        // Finder flags. Some of these flags mean different things
        // depending on the Finder version, so they're not documented here.
        // Applications may require some of these bits to be set, but
        // most other files do not.
        FinderFlags = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        // Position. This determines where in the window the file's
        // icon will be displayed. This may safely be set to 0 when
        // it's not needed. It is a QuickDraw Point: the vertical
        // coordinate, then the horizontal, both signed.
        ParentLocationY = BinaryPrimitives.ReadInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        ParentLocationX = BinaryPrimitives.ReadInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        // Folder number. This determines which window the file will be
        // displayed in. The value 0 means the main volume window, -2
        // means the desktop, and -3 means the trash. A positive value
        // is the ID number for a folder.
        FolderNumber = BinaryPrimitives.ReadInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        // flFINum (long word) file number
        // File number. This number must be unique for each file in the volume.
        FileNumber = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        offset += 4;

        // fIStBlk (word) first allocation block of data fork
        // First data fork allocation block. If the data fork has no
        // allocation blocks, this should be 0.
        DataForkAllocationBlock = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        // fILgLen (long word) logical end-of-file of data fork
        // Data fork size, in bytes.
        DataForkSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        offset += 4;

        // flPyLen (long word) physical end-of-file of data fork
        // Data fork allocated space, in bytes. This is the total size
        // of all the allocation blocks belonging to the data fork,
        // including any space that isn't used.
        DataForkAllocatedSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        offset += 4;

        // fIRStBlk (word) first allocation block of resource fork
        // First resource fork allocation block. If the resource fork
        // has no allocation blocks, this should be 0.
        ResourceForkAllocationBlock = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset, 2));
        offset += 2;

        // fIRLgLen (long word) logical end-of-file of resource fork
        // Resource fork size, in bytes.
        ResourceForkSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        offset += 4;

        // fIRPyLen (long word) physical end-of-file of resource fork
        // Resource fork allocated space, in bytes. This is the total
        // size of all the allocation blocks belonging to the resource
        // fork, including any space that isn't used.
        ResourceForkAllocatedSize = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset, 4));
        offset += 4;

        ValidateFork("Data", DataForkAllocationBlock, DataForkSize, DataForkAllocatedSize);
        ValidateFork("Resource", ResourceForkAllocationBlock, ResourceForkSize, ResourceForkAllocatedSize);

        // fICrDat (long word) date and time of creation
        // Creation date, in seconds since midnight January 1st 1904.
        CreationDate = new MfsTimestamp(data.Slice(offset, MfsTimestamp.Size));
        offset += MfsTimestamp.Size;

        // flMdDat (long word) date and time of last modification
        // Modification date, in seconds since midnight January 1st 1904.
        LastModificationDate = new MfsTimestamp(data.Slice(offset, MfsTimestamp.Size));
        offset += MfsTimestamp.Size;

        // flNam (byte) length of file name followed by file name
        var nameLength = data[offset];
        offset += 1;

        if (nameLength == 0)
        {
            throw new InvalidDataException("File name must not be empty.");
        }

        if (nameLength > data.Length - offset)
        {
            throw new InvalidDataException("File name extends beyond the directory block boundary.");
        }

        // flNam + 1 (bytes) characters of file name
        // File name. This field has a variable length and contains a
        // Pascal string. The first byte indicates the number of characters
        // in the string, and that many of the following bytes contain the
        // string.
        Name = new String255(data.Slice(offset, nameLength));
        offset += nameLength;

        // Use the declared length rather than Name.Length: a stored name may contain
        // an embedded null byte, which truncates Name but not the bytes consumed.
        bytesRead = offset;
        Debug.Assert(offset == MinSize + nameLength, "Did not read the expected number of bytes for the file directory block.");
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MfsFileDirectoryBlock"/> struct with the specified values.
    /// </summary>
    /// <param name="flags">The file directory block flags.</param>
    /// <param name="fileType">The file type.</param>
    /// <param name="creator">The file creator.</param>
    /// <param name="finderFlags">The Finder flags.</param>
    /// <param name="folderNumber">The folder number.</param>
    /// <param name="fileNumber">The unique file number.</param>
    /// <param name="dataForkAllocationBlock">The first allocation block of the data fork.</param>
    /// <param name="dataForkSize">The size of the data fork in bytes.</param>
    /// <param name="dataForkAllocatedSize">The allocated size of the data fork in bytes.</param>
    /// <param name="resourceForkAllocationBlock">The first allocation block of the resource fork.</param>
    /// <param name="resourceForkSize">The size of the resource fork in bytes.</param>
    /// <param name="resourceForkAllocatedSize">The allocated size of the resource fork in bytes.</param>
    /// <param name="creationDate">The creation date.</param>
    /// <param name="lastModificationDate">The last modification date.</param>
    /// <param name="name">The file name.</param>
    public MfsFileDirectoryBlock(
        MfsFileDirectoryBlockFlags flags,
        String4 fileType,
        String4 creator,
        ushort finderFlags,
        short folderNumber,
        uint fileNumber,
        ushort dataForkAllocationBlock,
        uint dataForkSize,
        uint dataForkAllocatedSize,
        ushort resourceForkAllocationBlock,
        uint resourceForkSize,
        uint resourceForkAllocatedSize,
        MfsTimestamp creationDate,
        MfsTimestamp lastModificationDate,
        String255 name)
    {
        Flags = flags;
        Version = 0;
        FileType = fileType;
        Creator = creator;
        FinderFlags = finderFlags;
        ParentLocationX = 0;
        ParentLocationY = 0;
        FolderNumber = folderNumber;
        FileNumber = fileNumber;
        DataForkAllocationBlock = dataForkAllocationBlock;
        DataForkSize = dataForkSize;
        DataForkAllocatedSize = dataForkAllocatedSize;
        ResourceForkAllocationBlock = resourceForkAllocationBlock;
        ResourceForkSize = resourceForkSize;
        ResourceForkAllocatedSize = resourceForkAllocatedSize;
        CreationDate = creationDate;
        LastModificationDate = lastModificationDate;
        Name = name;

        ValidateFork("Data", dataForkAllocationBlock, dataForkSize, dataForkAllocatedSize);
        ValidateFork("Resource", resourceForkAllocationBlock, resourceForkSize, resourceForkAllocatedSize);
        if (name.Length == 0)
        {
            throw new InvalidDataException("File name must not be empty.");
        }
    }

    /// <summary>
    /// Writes this file directory block to the specified span in big-endian format.
    /// </summary>
    /// <param name="data">The destination span. Must be at least <see cref="MinSize"/> + name length bytes.</param>
    /// <param name="bytesWritten">The number of bytes written to the span.</param>
    public readonly void WriteTo(Span<byte> data, out int bytesWritten)
    {
        int nameLength = Name.Length;
        int totalSize = MinSize + nameLength;
        if (data.Length < totalSize)
        {
            throw new ArgumentException($"Destination must be at least {totalSize} bytes long.", nameof(data));
        }

        int offset = 0;

        // fIFIags (byte)
        data[offset] = (byte)Flags;
        offset += 1;

        // fITyp (byte)
        data[offset] = Version;
        offset += 1;

        // flUsrWds: File type (4 bytes)
        FileType.AsReadOnlySpan().CopyTo(data.Slice(offset, String4.Size));
        offset += String4.Size;

        // File creator (4 bytes)
        Creator.AsReadOnlySpan().CopyTo(data.Slice(offset, String4.Size));
        offset += String4.Size;

        // Finder flags (word)
        BinaryPrimitives.WriteUInt16BigEndian(data.Slice(offset, 2), FinderFlags);
        offset += 2;

        // Position, a QuickDraw Point: vertical (word), then horizontal (word)
        BinaryPrimitives.WriteInt16BigEndian(data.Slice(offset, 2), ParentLocationY);
        offset += 2;

        BinaryPrimitives.WriteInt16BigEndian(data.Slice(offset, 2), ParentLocationX);
        offset += 2;

        // Folder number (word)
        BinaryPrimitives.WriteInt16BigEndian(data.Slice(offset, 2), FolderNumber);
        offset += 2;

        // flFINum (long word)
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), FileNumber);
        offset += 4;

        // fIStBlk (word)
        BinaryPrimitives.WriteUInt16BigEndian(data.Slice(offset, 2), DataForkAllocationBlock);
        offset += 2;

        // fILgLen (long word)
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), DataForkSize);
        offset += 4;

        // flPyLen (long word)
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), DataForkAllocatedSize);
        offset += 4;

        // fIRStBlk (word)
        BinaryPrimitives.WriteUInt16BigEndian(data.Slice(offset, 2), ResourceForkAllocationBlock);
        offset += 2;

        // fIRLgLen (long word)
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), ResourceForkSize);
        offset += 4;

        // fIRPyLen (long word)
        BinaryPrimitives.WriteUInt32BigEndian(data.Slice(offset, 4), ResourceForkAllocatedSize);
        offset += 4;

        // fICrDat (long word)
        CreationDate.WriteTo(data.Slice(offset, MfsTimestamp.Size));
        offset += MfsTimestamp.Size;

        // flMdDat (long word)
        LastModificationDate.WriteTo(data.Slice(offset, MfsTimestamp.Size));
        offset += MfsTimestamp.Size;

        // flNam (byte) length of file name
        data[offset] = (byte)nameLength;
        offset += 1;

        // flNam + 1 (bytes) characters of file name
        Name.AsReadOnlySpan()[..nameLength].CopyTo(data.Slice(offset, nameLength));
        offset += nameLength;

        bytesWritten = offset;
        Debug.Assert(offset == MinSize + nameLength, "Did not write the expected number of bytes for the file directory block.");
    }

    private static void ValidateFork(
        string forkName,
        ushort allocationBlock,
        uint logicalSize,
        uint allocatedSize)
    {
        if (logicalSize > allocatedSize)
        {
            throw new InvalidDataException(
                $"{forkName} fork logical size ({logicalSize}) exceeds allocated size ({allocatedSize}).");
        }

        if (logicalSize > 0 && allocationBlock == 0)
        {
            throw new InvalidDataException(
                $"{forkName} fork has non-zero size but no starting allocation block.");
        }
    }
}
