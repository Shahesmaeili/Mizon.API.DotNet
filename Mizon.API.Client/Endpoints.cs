namespace Mizon.API.Client;

public static class Endpoints
{
    private const string BASE_URL = "https://localhost:5128";
    public const string MIZON_HUB_URL = "https://localhost:5128/mizonHub";


    private const string CLIENTS_CONTROLER = $"{BASE_URL}/Clients";
    private const string MUSICS_CONTROLER = $"{BASE_URL}/Musics";
    private const string MEDIAS_CONTROLER = $"{BASE_URL}/Medias";
    private const string STORIES_CONTROLER = $"{BASE_URL}/Stories";
    private const string SEARCH_CONTROLER = $"{BASE_URL}/Search";


    public static class Clients
    {
        public const string REGISTER = $"{CLIENTS_CONTROLER}/Register";
        public const string LOGIN = $"{CLIENTS_CONTROLER}/Login";
        public const string LOGOUT = $"{CLIENTS_CONTROLER}/Logout";
        public const string ME = $"{CLIENTS_CONTROLER}/Me";
        public const string ClientMoodTypes = $"{CLIENTS_CONTROLER}/ClientMoodTypes";
        public const string ClientMoodPreviews = $"{CLIENTS_CONTROLER}/ClientMoodPreviews";
        public const string ClientMood = $"{CLIENTS_CONTROLER}/ClientMood";
        public const string Sessions = $"{CLIENTS_CONTROLER}/Sessions";
        public const string TerminateSession = $"{CLIENTS_CONTROLER}/TerminateSession";
        public const string TerminateOtherSessions = $"{CLIENTS_CONTROLER}/TerminateOtherSessions";
        public const string UpdateSessionInactivity = $"{CLIENTS_CONTROLER}/UpdateSessionInactivity";
        public const string ConfirmSession = $"{CLIENTS_CONTROLER}/ConfirmSession";
        public const string ClientProfile = $"{CLIENTS_CONTROLER}/ClientProfile";
        public const string FollowingActivities = $"{CLIENTS_CONTROLER}/FollowingActivities";
        public const string WindowsExplorerMenu = $"{CLIENTS_CONTROLER}/WindowsExplorerMenu";
    }


    public static class Persons
    {
        public const string PersonProfile = $"{BASE_URL}/Persons/PersonProfile";
        public const string PersonMusics = $"{BASE_URL}/Persons/PersonMusics";
        public const string FeaturedPersons = $"{BASE_URL}/Persons/FeaturedPersons";
        public const string PersonFollow = $"{BASE_URL}/Persons/PersonFollow";
    }

    public static class Musics
    {
        public const string MUSIC = $"{MUSICS_CONTROLER}/Music";
        public const string MusicFileWaveform = $"{MUSICS_CONTROLER}/MusicFileWaveform";
        public const string MusicFileStructures = $"{MUSICS_CONTROLER}/MusicFileStructures";
        public const string MusicSuggestion = $"{MUSICS_CONTROLER}/MusicSuggestion";
        public const string MusicFile = $"{MUSICS_CONTROLER}/MusicFile";
        public const string MusicStemMix = $"{MUSICS_CONTROLER}/MusicStemMix";
        public const string MusicVoiceVariants = $"{MUSICS_CONTROLER}/MusicVoiceVariants";
        public const string MusicLyric = $"{MUSICS_CONTROLER}/MusicLyric";
        public const string MusicLyricLine = $"{MUSICS_CONTROLER}/MusicLyricLine";
        public const string MusicReaction = $"{MUSICS_CONTROLER}/MusicReaction";
        public const string MusicReactions = $"{MUSICS_CONTROLER}/MusicReactions";
        public const string MusicReactionTypes = $"{MUSICS_CONTROLER}/MusicReactionTypes";
        public const string MusicGenreTypes = $"{MUSICS_CONTROLER}/MusicGenreTypes";
        public const string MusicAlbumDetails = $"{MUSICS_CONTROLER}/MusicAlbumDetails";
        public const string MusicAlbumMusics = $"{MUSICS_CONTROLER}/MusicAlbumMusics";
        public const string MusicContributorMusics = $"{MUSICS_CONTROLER}/MusicContributorMusics";
        public const string MusicComments = $"{MUSICS_CONTROLER}/MusicComments";
        public const string MusicCommentVote = $"{MUSICS_CONTROLER}/MusicCommentVote";
        public const string MusicCommentTagSearch = $"{MUSICS_CONTROLER}/MusicCommentTagSearch";
        public const string MusicCommentCreate = $"{MUSICS_CONTROLER}/MusicCommentCreate";
        public const string MusicContributors = $"{MUSICS_CONTROLER}/MusicContributors";
        public const string MusicView = $"{MUSICS_CONTROLER}/MusicView";
        public const string MusicPlay = $"{MUSICS_CONTROLER}/MusicPlay";
        public const string MusicPlaylists = $"{MUSICS_CONTROLER}/MusicPlaylists";
        public const string MusicLibrary = $"{MUSICS_CONTROLER}/MusicLibrary";
        public const string MusicFeatures = $"{MUSICS_CONTROLER}/MusicFeatures";
        public const string MusicViewTrend = $"{MUSICS_CONTROLER}/MusicViewTrend";
        public const string MusicViewHistory = $"{MUSICS_CONTROLER}/MusicViewHistory";
        public const string MusicCommentInsights = $"{MUSICS_CONTROLER}/MusicCommentInsights";
        public const string MusicListeningInsights = $"{MUSICS_CONTROLER}/MusicListeningInsights";
        public const string MusicPlaylistInsights = $"{MUSICS_CONTROLER}/MusicPlaylistInsights";
        public const string MusicPulseInsights = $"{MUSICS_CONTROLER}/MusicPulseInsights";
        public const string MusicLike = $"{MUSICS_CONTROLER}/MusicLike";
        public const string MusicPlaylistDetails = $"{MUSICS_CONTROLER}/MusicPlaylistDetails";
        public const string MusicPlaylistMembership = $"{MUSICS_CONTROLER}/MusicPlaylistMembership";
        public const string MusicPlaylistCreate = $"{MUSICS_CONTROLER}/MusicPlaylistCreate";

        
    }


    public static class Medias
    {
        public const string Media = $"{MEDIAS_CONTROLER}/Media";
        public const string PeerManifest = $"{MEDIAS_CONTROLER}/PeerManifest";

    }

    public static class Stories
    {
        public const string List = $"{STORIES_CONTROLER}/Stories";
        public const string MusicStories = $"{STORIES_CONTROLER}/MusicStories";
        public const string StoryDetails = $"{STORIES_CONTROLER}/StoryDetails";
        public const string StoryView = $"{STORIES_CONTROLER}/StoryView";
        public const string StoryLike = $"{STORIES_CONTROLER}/StoryLike";
        public const string StoryCreate = $"{STORIES_CONTROLER}/StoryCreate";
    }

    public static class Search
    {
        public const string Global = $"{SEARCH_CONTROLER}/Global";
    }
}
