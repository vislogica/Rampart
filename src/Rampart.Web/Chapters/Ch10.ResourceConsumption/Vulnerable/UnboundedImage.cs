namespace Rampart.Web.Chapters.Ch10.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class UnboundedImage
{
    #region book: image-vulnerable
    // No check on the declared dimensions: a bitmap of the size stated in the file is prepared
    // in memory. A file of a few bytes that declares huge dimensions makes the server allocate
    // an outrageous amount of memory (the so-called "decompression bomb").
    public static long AllocateBitmap(int declaredWidth, int declaredHeight)
    {
        // STEP 1: memory needed: 4 bytes for every pixel declared in the file.
        long pixelCount = (long)declaredWidth * declaredHeight;
        long bytes = pixelCount * 4;

        // STEP 2: allocate all that memory, without asking whether the dimensions make sense.
        byte[] bitmap = new byte[bytes];
        return bitmap.LongLength;
    }
    #endregion
}
