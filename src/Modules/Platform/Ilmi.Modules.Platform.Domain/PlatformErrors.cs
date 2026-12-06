using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Domain;

public static class PlatformErrors
{
    public static readonly Error AttachmentFileNameInvalid = Error.Validation("attachment.file_name_invalid", "The file name is required (max 255 characters).");
    public static readonly Error AttachmentExtensionInvalid = Error.Validation("attachment.extension_invalid", "The file must have an extension of 1 to 10 letters or digits.");
    public static readonly Error AttachmentContentTypeInvalid = Error.Validation("attachment.content_type_invalid", "The content type is required (max 150 characters).");
    public static readonly Error AttachmentEmpty = Error.Validation("attachment.empty", "The file is empty.");
    public static readonly Error AttachmentHashInvalid = Error.Validation("attachment.hash_invalid", "The SHA-256 hash must be 32 bytes.");
}
