namespace socihr_backend.Helpers;

public static class TickHelper
{
    public static int Ticked(string platformName, bool isLiked, bool isCommented, bool isShared)
    {
        return (isLiked ? 1 : 0) + (isCommented ? 1 : 0) + (isShared ? 1 : 0);
    }

    public static int Expected(string platformName)
    {
        return 3;
    }

    public static int Missed(string platformName, bool isLiked, bool isCommented, bool isShared)
    {
        return Expected(platformName) - Ticked(platformName, isLiked, isCommented, isShared);
    }
}
