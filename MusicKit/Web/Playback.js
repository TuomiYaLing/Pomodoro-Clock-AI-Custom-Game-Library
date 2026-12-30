// Runs only on the selected official origin. No cookie, storage, account, URL or media source reads.
((cmd,ms)=>{
 const docs=[document];
 for(const f of document.querySelectorAll('iframe')){
  try{if(f.contentDocument && f.contentWindow.location.origin===location.origin)docs.push(f.contentDocument);}catch{}
  if(docs.length>=6)break;
 }
 const all=docs.flatMap(d=>Array.from(d.querySelectorAll('audio,video')).filter(a=>a.readyState>0));
 const audio=all.find(a=>!a.paused&&!a.ended&&a.tagName==='AUDIO')||all.find(a=>!a.paused&&!a.ended)||all.find(a=>a.tagName==='AUDIO')||all[0];
 const roots=docs.flatMap(d=>Array.from(d.querySelectorAll('.m-playbar,.mod_player,.player__ft,.playBar,.play-bar,.player-bar,.player_bar,.music_player,#playbar,#player,.sktPlayer,.skt-player,#musicPlayer,[data-shijian-player]')));
 function button(selector){for(const root of roots){for(const el of root.querySelectorAll(selector)){
   if(el.getClientRects().length&& !el.disabled && el.getAttribute('aria-disabled')!=='true'&&!el.classList.contains('disabled'))return el;
 }}return null;}
 const previous=button('.prv,.btn_big_prev,.btn_prev,.btnPrev,.icon-prev,[title^="上一首"],[aria-label="上一首"]');
 const next=button('.nxt,.btn_big_next,.btn_next,.btnNext,.icon-next,[title^="下一首"],[aria-label="下一首"]');
 const pause=button('.btn_big_play--pause,.pas,[title^="暂停"],[aria-label="暂停"]');
 const toggle=pause||button('.ply,.btn_big_play,.btn_play,[title^="播放"],[aria-label="播放"]');
 const playing=audio?!audio.paused&&!audio.ended:!!pause;
 const seek=!!(audio&&Number.isFinite(audio.duration)&&audio.duration>0&&audio.seekable.length);
 if(cmd==='toggle'||(cmd==='pause'&&playing)){
  if(audio){if(playing)audio.pause();else audio.play().catch(()=>{});}else if(toggle)toggle.click();
 }else if(cmd==='prev'&&previous)previous.click();
 else if(cmd==='next'&&next)next.click();
 else if(cmd==='seek'&&seek)audio.currentTime=Math.max(0,Math.min(audio.duration,ms/1000));
 let title='';
 for(const doc of docs){try{const meta=doc.defaultView.navigator.mediaSession?.metadata;if(meta?.title){title=meta.title+(meta.artist?' · '+meta.artist:'');break;}}catch{}}
 if(!title)for(const root of roots){const label=root.querySelector('.words .name,.song_name,.song-name,.player_music__info a,.audioName,[data-song-title]');if(label?.textContent){title=label.textContent.trim();break;}}
 function clock(s){return s.split(':').reduce((v,n)=>v*60+Number(n),0)*1000;}
 let duration=audio&&Number.isFinite(audio.duration)?Math.round(audio.duration*1000):0;
 let position=audio?Math.round(audio.currentTime*1000):0;
 if(!duration)for(const root of roots){const t=root.querySelector('.time,.player_music__time,.play_time,.music-time')?.textContent.match(/\d{1,3}:\d\d/g);if(t?.length>=2){position=clock(t[0]);duration=clock(t[1]);break;}}
 return {title:title.slice(0,120),duration,position,playing,toggle:!!(audio||toggle),prev:!!previous,next:!!next,seek};
})
