using Fusion;
using UnityEngine;
using UltimaCinta.CameraSystem;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private int RecordedSeconds { get; set; }
        [Networked] private TickTimer NextFilmSample { get; set; }
        private int localFilm, savedFilm, observedFilm, observedChapter=-1;
        private float localSecond;
        private CameraResourceController fieldCamera;
        private SanityController cameraOwner;
        private int Film => IsNetworkSession ? RecordedSeconds : localFilm;
        public bool FootageComplete => gameConfig && Film >= gameConfig.ChapterFootageSeconds;
        public string FootageLabel => gameConfig ? $"{Film/60}/{gameConfig.ChapterFootageSeconds/60} min de cinta" : "";
        private static string FilmKey(int chapter) => "ultima-cinta.archivo.metraje."+chapter;

        private void StartFootage(int chapter,bool online)
        {
            int resume=Mathf.Clamp(PlayerPrefs.GetInt(FilmKey(chapter),0),0,gameConfig.ChapterFootageSeconds);
            if(online) RecordedSeconds=resume;
            else localFilm=resume;
            observedChapter=chapter;
            savedFilm=observedFilm=resume;
        }

        private void TickFootageOnline()
        {
            if(FootageComplete || !NetworkSessionInitialized) return;
            if(!NextFilmSample.IsRunning)
            {
                NextFilmSample=TickTimer.CreateFromSeconds(Runner,1);
                return;
            }
            if(!NextFilmSample.Expired(Runner)) return;
            NextFilmSample=TickTimer.CreateFromSeconds(Runner,1);
            foreach(var player in NetworkPlayerAvatar.ActivePlayers)
            {
                if(!player || player.ActiveRunner!=Runner || !player.IsNetworkStarted || player.IsDead ||
                   player.InsideVan || !player.CameraRecording || !IndoorMap.Contains(player.transform.position)) continue;
                RecordedSeconds++;
                break;
            }
        }

        private void UpdateFootage()
        {
            if(!gameConfig || !CurrentType || !_clock || _clock.HasEnded) return;
            if(!IsNetworkSession && !FootageComplete)
            {
                if(!fieldCamera)
                {
                    fieldCamera=FindAnyObjectByType<CameraResourceController>();
                    if(fieldCamera) cameraOwner=fieldCamera.GetComponent<SanityController>();
                }
                if(fieldCamera && fieldCamera.IsRecording && cameraOwner && !cameraOwner.IsDead && IndoorMap.Contains(fieldCamera.transform.position))
                {
                    localSecond+=Time.deltaTime;
                    int whole=Mathf.FloorToInt(localSecond);
                    localFilm=Mathf.Min(gameConfig.ChapterFootageSeconds,localFilm+whole);
                    localSecond-=whole;
                }
            }
            if(observedChapter!=Chapter)
            {
                observedChapter=Chapter;
                savedFilm=PlayerPrefs.GetInt(FilmKey(Chapter),0);
            }
            observedFilm=Film;
            if(observedFilm/60 > savedFilm/60) SaveFootage();
        }

        private void SaveFootage()
        {
            if(observedChapter<0 || observedFilm<=savedFilm) return;
            string key=FilmKey(observedChapter);
            savedFilm=Mathf.Max(observedFilm,PlayerPrefs.GetInt(key,0));
            PlayerPrefs.SetInt(key,savedFilm);
            PlayerPrefs.Save();
        }
        private void OnDisable() => SaveFootage();
        private void OnApplicationPause(bool paused) { if(paused) SaveFootage(); }
    }
}
