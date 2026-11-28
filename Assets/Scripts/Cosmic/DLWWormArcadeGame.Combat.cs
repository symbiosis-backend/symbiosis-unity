using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWWormArcadeGame
    {
        private readonly int[] weaponLevel = new int[DLWCorrosionArcadeWeapons.Count], damageBonus = new int[DLWCorrosionArcadeWeapons.Count], extraRounds = new int[DLWCorrosionArcadeWeapons.Count], criticalBonus = new int[DLWCorrosionArcadeWeapons.Count];
        private readonly float[] weaponCooldown = new float[DLWCorrosionArcadeWeapons.Count];
        private readonly int[] offeredWeapon = new int[3], offeredKind = new int[3];
        private readonly int[] segmentIds = new int[MaxSegments];
        private readonly Vector2[] bulletVelocity = new Vector2[MaxBullets];
        private readonly float[] bulletDamage = new float[MaxBullets], bulletRange = new float[MaxBullets];
        private readonly int[] bulletWeapon = new int[MaxBullets], bulletPierce = new int[MaxBullets], bulletBounces = new int[MaxBullets];
        private readonly ulong[] bulletHits = new ulong[MaxBullets];
        private readonly bool[] bulletCritical = new bool[MaxBullets];
        private readonly float[] bulletFuse = new float[MaxBullets];
        private readonly float[] poisonUntil = new float[MaxSegments], poisonDps = new float[MaxSegments], vulnerableUntil = new float[MaxSegments];
        private float combatTime, statusTick, gravityUntil;
        private Vector2 gravityPoint;
        private Image gravityZone, drone;
        private DLWCorrosionArcadeHitFx hitFx;
        private DLWArcadeShipGraphic shipGraphic;
        private static readonly Color[] ProjectilePalette={new Color(1f,.88f,.35f),new Color(.3f,1f,.8f),new Color(.8f,.4f,1f),Color.white,new Color(1f,.65f,.3f),new Color(1f,.3f,.08f),new Color(.45f,.65f,1f),new Color(1f,.5f,.25f),new Color(.4f,.9f,1f),new Color(.7f,1f,.3f),new Color(.6f,1f,.15f),new Color(.5f,.6f,1f),new Color(.7f,.4f,1f),new Color(1f,.7f,.4f),new Color(.85f,1f,.8f),new Color(.4f,1f,.8f)};
        private bool weaponOffer, pendingWeaponOffer;
        private float slowUntil;
        private struct TeslaChain
        {
            internal bool Active,Critical;
            internal Vector2 Origin;
            internal ulong Visited;
            internal float Damage,NextAt;
            internal int Remaining;
        }
        private readonly TeslaChain[] teslaChains=new TeslaChain[12];
        private readonly int[] teslaTargets=new int[DLWArcadePackRules.PackCount];
        private readonly float[] teslaDistances=new float[DLWArcadePackRules.PackCount];
        private DLWArcadeTeslaArcs teslaArcs;
        private int nextTeslaChain;

        private void BuildCombatVisuals()
        {
            gravityZone=Panel(playfield,"GravityZone",new Color(.55f,.3f,1f,.12f),Vector2.zero,Vector2.zero);
            gravityZone.sprite=CircleSprite();gravityZone.gameObject.SetActive(false);gravityZone.transform.SetAsFirstSibling();
            drone=Panel(playfield,"SupportDrone",Color.white,Vector2.zero,Vector2.zero);
            var droneArt=DLWCorrosionShipArt.LoadDrone();
            if(droneArt!=null){drone.sprite=droneArt;drone.preserveAspect=true;}
            else DLWCorrosionArcadeArt.Apply(drone,"player");
            drone.gameObject.SetActive(false);
        }

        private void ResetCombatWave()
        {
            Array.Clear(poisonUntil,0,MaxSegments);Array.Clear(poisonDps,0,MaxSegments);Array.Clear(vulnerableUntil,0,MaxSegments);
            combatTime=statusTick=slowUntil=gravityUntil=0f;
            Array.Clear(teslaChains,0,teslaChains.Length);teslaArcs?.Clear();
            gravityZone.gameObject.SetActive(false);
        }

        private void UpdateStatuses(float dt)
        {
            drone.gameObject.SetActive(weaponLevel[15]>0);
            if(weaponLevel[15]>0)Place(drone.rectTransform,DronePosition(),new Vector2(.027f,.027f*playfield.rect.width/Mathf.Max(1f,playfield.rect.height)));
            gravityZone.gameObject.SetActive(combatTime<gravityUntil);
            if(combatTime<gravityUntil)
            {
                Place(gravityZone.rectTransform,gravityPoint,new Vector2(.22f,.22f*playfield.rect.width/Mathf.Max(1f,playfield.rect.height)));
                for(int i=1;i<segmentCount;i++)if(BodyVisible(i) && PixelDistance(SegmentPosition(i),gravityPoint)<.11f){slowUntil=Mathf.Max(slowUntil,combatTime+.12f);break;}
            }
            statusTick-=dt;if(statusTick>0f)return;statusTick=.35f;
            for(int pack=0;pack<DLWArcadePackRules.PackCount && playing;pack++)
            {
                if(!packState.IsAlive(pack) || poisonUntil[pack]<=combatTime)continue;
                int member=FirstMember(pack);if(member>0)DamageSegment(member,poisonDps[pack]*.35f,false,10);
            }
        }

        private Vector2 DronePosition() => new Vector2(Mathf.Clamp(CannonX+Mathf.Sin(combatTime*1.8f)*.065f,.025f,.975f),.24f+Mathf.Cos(combatTime*1.8f)*.025f);

        private int InstalledCount()
        {
            int count=0;
            foreach(int rank in weaponLevel)if(rank>0)count++;
            return Mathf.Max(1,count);
        }

        private float WeaponDamage(int weapon)
        {
            var spec=DLWCorrosionArcadeWeapons.Get((DLWArcadeWeaponKind)weapon);
            return spec.Damage*(1f+damageBonus[weapon]/100f)*(1f+.12f*Mathf.Max(0,weaponLevel[weapon]-1))*(weapon==0 ? 1f : .55f)*ArmoryDamageMultiplier(weapon);
        }

        private void ResetWeapons()
        {
            Array.Clear(weaponLevel,0,weaponLevel.Length); Array.Clear(damageBonus,0,damageBonus.Length);
            Array.Clear(extraRounds,0,extraRounds.Length); Array.Clear(criticalBonus,0,criticalBonus.Length);
            Array.Clear(weaponCooldown,0,weaponCooldown.Length); weaponLevel[0]=1;
            slowUntil=0f; pendingWeaponOffer=weaponOffer=false;
            shipGraphic?.SetLoadout(weaponLevel);
        }

        private string LoadoutText()
        {
            var text=new StringBuilder();
            for(int i=0;i<DLWCorrosionArcadeWeapons.Count;i++)if(weaponLevel[i]>0)
            {
                if(text.Length>0)text.Append(" · ");
                text.Append(T(DLWCorrosionArcadeWeapons.NameKey((DLWArcadeWeaponKind)i))).Append(' ').Append(weaponLevel[i]);
            }
            return text.ToString();
        }

        private void ShowUpgrades()
        {
            playing=false; pointerHeld=draggingPlayfield=false;
            for(int shot=0;shot<MaxBullets;shot++)SetBullet(shot,false);
            result.SetActive(false); upgrades.SetActive(true); upgrades.transform.SetAsLastSibling();
            weaponOffer=pendingWeaponOffer && InstalledCount()<5;
            upgradeInstruction.text=weaponOffer?AT("Установи одно оружие. На корабле доступны четыре дополнительных модуля.","Install one weapon. The ship has four additional module slots.","Bir silah tak. Gemide dört ek modül yuvası var.","Installiere eine Waffe. Vier zusätzliche Modulplätze sind verfügbar."):
                AT("Выбери одну карточку. Усиление действует до конца боя.","Choose one card. The upgrade lasts for this run.","Bir kart seç. Geliştirme bu savaş boyunca geçerli.","Wähle eine Karte. Verbesserung gilt für diesen Kampf.");
            upgradeTitle.text=T(weaponOffer ? "dlw.worm.weapon.choose" : "dlw.worm.upgrade.title");
            int[] candidates=new int[DLWCorrosionArcadeWeapons.Count]; int candidateCount=0;
            for(int i=0;i<DLWCorrosionArcadeWeapons.Count;i++)if(weaponOffer ? weaponLevel[i]==0 && IsRunArmoryWeaponSelected(i) : weaponLevel[i]>0)candidates[candidateCount++]=i;
            int visibleChoices=weaponOffer?Mathf.Min(3,candidateCount):3;
            int guaranteed=dropsWithoutEpic>=9 ? 2 : dropsWithoutRare>=4 ? 1 : 0;
            int highest=0;
            string[] kinds={"damage","beams","critical"};
            Color[] colors={new Color(.78f,.82f,.72f),new Color(.35f,.74f,1f),new Color(.82f,.48f,1f),new Color(1f,.74f,.25f)};
            for(int i=0;i<3;i++)
            {
                // A selected deck can leave only one or two new modules; do not invent duplicate offers.
                bool available=!weaponOffer || candidateCount>0;
                upgradeButtons[i].gameObject.SetActive(available);
                if(!available)continue;
                float cardLeft=(1f-visibleChoices*.28f-(visibleChoices-1)*.025f)*.5f+i*.305f;
                Stretch((RectTransform)upgradeButtons[i].transform,new Vector2(cardLeft,.12f),new Vector2(cardLeft+.28f,.77f),Vector2.zero,Vector2.zero);
                int pick=UnityEngine.Random.Range(0,candidateCount);
                offeredWeapon[i]=candidates[pick];
                // New weapon choices are distinct; installed-weapon upgrades may target the same system.
                if(weaponOffer){candidates[pick]=candidates[--candidateCount];}
                int rarity=DLWWormArcadeLevels.Rarity(UnityEngine.Random.value);
                if(i==0)rarity=Mathf.Max(rarity,guaranteed);
                highest=Mathf.Max(highest,rarity);offeredRarity[i]=rarity;
                DLWCorrosionShipArt.ApplyRarityFrame(upgradeButtons[i],rarity);
                int kind=i;
                if(kind==1 && extraRounds[offeredWeapon[i]]>=4)kind=0;
                if(kind==2 && criticalBonus[offeredWeapon[i]]>=60)kind=0;
                offeredKind[i]=kind;
                var label=upgradeButtons[i].GetComponentInChildren<TMP_Text>();
                upgradeButtons[i].interactable=true;label.color=colors[rarity];
                upgradeButtons[i].GetComponent<Outline>().effectColor=new Color(colors[rarity].r,colors[rarity].g,colors[rarity].b,.65f);
                upgradeIcons[i].SetWeapon((DLWArcadeWeaponKind)offeredWeapon[i],Mathf.Max(1,weaponLevel[offeredWeapon[i]]));
                string name=T(DLWCorrosionArcadeWeapons.NameKey((DLWArcadeWeaponKind)offeredWeapon[i]));
                var spec=DLWCorrosionArcadeWeapons.Get((DLWArcadeWeaponKind)offeredWeapon[i]);
                string distance=T(spec.Range<=.42f ? "dlw.worm.range.short" : spec.Range<.8f ? "dlw.worm.range.medium" : "dlw.worm.range.long");
                int shownBonus=DLWWormArcadeLevels.UpgradeBonus(kind,rarity);
                if(kind==1)shownBonus=Mathf.Min(shownBonus,4-extraRounds[offeredWeapon[i]]);
                if(kind==2)shownBonus=Mathf.Min(shownBonus,60-criticalBonus[offeredWeapon[i]]);
                upgradeRarities[i].text=T("dlw.worm.rarity."+rarity);
                upgradeRarities[i].color=colors[rarity];
                upgradeNames[i].text=name;
                upgradeButtons[i].transform.Find("Action").GetComponent<TMP_Text>().text=weaponOffer?
                    AT("УСТАНОВИТЬ","INSTALL","TAK","INSTALLIEREN"):AT("ПРИМЕНИТЬ","APPLY","UYGULA","ANWENDEN");
                string[] effectNames={AT("УРОН","DAMAGE","HASAR","SCHADEN"),AT("СНАРЯДЫ В ЗАЛПЕ","SHOTS PER VOLLEY","YAYLIM ATIŞLARI","SCHÜSSE PRO SALVE"),AT("КРИТИЧЕСКИЙ ШАНС","CRITICAL CHANCE","KRİTİK ŞANSI","KRIT-CHANCE")};
                upgradeRanks[i].text=weaponOffer?AT("БОНУС УРОНА +","DAMAGE BONUS +","HASAR BONUSU +","SCHADENSBONUS +")+DLWWormArcadeLevels.UpgradeBonus(0,rarity)+"%":effectNames[kind]+" · "+weaponLevel[offeredWeapon[i]]+"/5";
                label.color=new Color(.96f,.92f,.80f);
                label.fontSizeMin=weaponOffer?24:60;label.fontSizeMax=weaponOffer?32:76;
                label.text=weaponOffer?distance:"+"+shownBonus+(kind==1?"":"%");
                upgradeSupports[i].text=weaponOffer?T("dlw.worm.weapon.desc."+offeredWeapon[i]):kind==0?
                    AT("Урон этого оружия до конца боя","Weapon damage for this run","Bu savaş için silah hasarı","Waffenschaden für diesen Kampf"):kind==1?
                    AT("Шире залп, слабее каждый снаряд","Wider volley, weaker individual shots","Geniş yayılım, daha zayıf tek atışlar","Breitere Salve, schwächere Einzelschüsse"):
                    AT("Критический удар наносит ×2 урона","Critical hits deal ×2 damage","Kritik vuruş ×2 hasar verir","Kritische Treffer verursachen ×2 Schaden");

            }
            dropsWithoutRare=highest>=1 ? 0 : dropsWithoutRare+1;
            dropsWithoutEpic=highest>=2 ? 0 : dropsWithoutEpic+1;
            buildLabel.text=LoadoutText()+"   ·   "+L("dlw.worm.weapon.slots",InstalledCount()-1);
        }

        private void ChooseUpgrade(int choice)
        {
            if(!upgrades.activeSelf || choice<0 || choice>=3)return;
            int weapon=offeredWeapon[choice],rarity=offeredRarity[choice];
            if(weaponOffer)
            {
                if(weaponLevel[weapon]>0 || InstalledCount()>=5)return;
                weaponLevel[weapon]=1;
                damageBonus[weapon]=DLWWormArcadeLevels.UpgradeBonus(0,rarity);
            }
            else
            {
                if(weaponLevel[weapon]<=0)return;
                int kind=offeredKind[choice],bonus=DLWWormArcadeLevels.UpgradeBonus(kind,rarity);
                if(kind==0)damageBonus[weapon]+=bonus;
                else if(kind==1)extraRounds[weapon]=Mathf.Min(4,extraRounds[weapon]+bonus);
                else criticalBonus[weapon]=Mathf.Min(60,criticalBonus[weapon]+bonus);
                weaponLevel[weapon]=Mathf.Min(5,weaponLevel[weapon]+1);
            }
            damageRank=damageBonus[0];beamRank=extraRounds[0];criticalRank=criticalBonus[0];
            shipGraphic.SetLoadout(weaponLevel);
            nodeDropQueued=pendingWeaponOffer=weaponOffer=false;
            if(resumeWaveAfterUpgrade)
            {
                resumeWaveAfterUpgrade=false;upgrades.SetActive(false);playing=true;
                pointerHeld=draggingPlayfield=false;
                for(int i=0;i<DLWCorrosionArcadeWeapons.Count;i++)weaponCooldown[i]=Mathf.Max(.15f,weaponCooldown[i]);
                UpdateHud();
            }
            else{upgrades.SetActive(false);playing=packState.RemainingCount>0;UpdateHud();}
        }

        private void Fire(float dt, bool triggerHeld = true)
        {
            for(int weapon=0;weapon<DLWCorrosionArcadeWeapons.Count;weapon++)
            {
                if(weaponLevel[weapon]==0 || (!triggerHeld && weapon!=15))continue;
                if(weaponCooldown[weapon]>0f)continue;
                var spec=DLWCorrosionArcadeWeapons.Get((DLWArcadeWeaponKind)weapon);
                int count=Mathf.Min(9,spec.Projectiles+extraRounds[weapon]);
                int emitted=0;
                for(int slot=0;slot<MaxBullets && emitted<count;slot++)
                {
                    if(bulletActive[slot])continue;
                    float fan=count==1 ? 0f : (emitted/(float)(count-1)-.5f)*Mathf.Max(spec.Spread,.12f);
                    if(weapon==9)fan+=(emitted%2==0 ? .8f : -.8f);
                    bulletPositions[slot]=new Vector2(Mathf.Clamp(CannonX+(emitted-(count-1)*.5f)*.008f,.02f,.98f),.23f);
                    bulletVelocity[slot]=new Vector2(Mathf.Sin(fan),Mathf.Cos(fan))*spec.Speed;
                    bulletFuse[slot]=float.PositiveInfinity;
                    if(weapon==15)bulletPositions[slot]=DronePosition();
                    if(weapon==13 || weapon==15)
                    {
                        int target=NearestSegment(bulletPositions[slot]);
                        if(target>=0)
                        {
                            var destination=SegmentPosition(target);
                            float flight=Mathf.Min(spec.Range,(destination-bulletPositions[slot]).magnitude)/spec.Speed;
                            if(weapon==13)
                            {
                                var predicted=DLWWormArcadeLevels.Serpentine(wormTravel+recoilOffset[target]+DLWWormArcadeLevels.Get(level).WormSpeed*flight-target*SegmentWidth());
                                destination=new Vector2(predicted.X,predicted.Y);bulletFuse[slot]=combatTime+flight;
                            }
                            bulletVelocity[slot]=(destination-bulletPositions[slot]).normalized*spec.Speed;
                        }
                        else if(weapon==13)bulletFuse[slot]=combatTime+1f;
                    }
                    bulletCritical[slot]=UnityEngine.Random.value<DLWWormArcadeLevels.CriticalChance(criticalBonus[weapon]);
                    bulletDamage[slot]=WeaponDamage(weapon)/Mathf.Sqrt(count)*(bulletCritical[slot]?2f:1f);
                    bulletWeapon[slot]=weapon;bulletPierce[slot]=Mathf.Max(1,spec.Pierce);
                    bulletRange[slot]=spec.Range;bulletHits[slot]=0;bulletBounces[slot]=0;
                    SetBullet(slot,true);StyleProjectile(slot);emitted++;
                }
                if(emitted>0){weaponCooldown[weapon]=spec.Cooldown*(1f-.05f*(weaponLevel[weapon]-1));DLWCorrosionArcadeAudio.Shot(gameObject,weapon);}
            }
        }

        private void StyleProjectile(int slot)
        {
            int kind=bulletWeapon[slot];

            bullets[slot].color=ProjectilePalette[kind];
            bullets[slot].sprite=kind==2 || kind==5 || kind==6 || kind==8 || kind>=10 ? CircleSprite()
                : kind==1 || kind==3 ? null : DLWCorrosionArcadeArt.Load("projectile");
            bullets[slot].preserveAspect=kind!=1 && kind!=3;
            float width=kind==2 || kind==7 ? .018f : kind==1 || kind==3 ? .004f : .008f;
            float height=width*playfield.rect.width/Mathf.Max(1f,playfield.rect.height);
            if(kind==1 || kind==3)height=.09f;
            else if(kind==0 || kind==8)height=.04f;
            if(kind==14){width=.035f+.11f*(1f-bulletRange[slot]/.30f);height=.035f;}
            Place(bullets[slot].rectTransform,bulletPositions[slot],new Vector2(width,height));
            bullets[slot].rectTransform.localEulerAngles=new Vector3(0,0,-Mathf.Atan2(bulletVelocity[slot].x*playfield.rect.width,bulletVelocity[slot].y*playfield.rect.height)*Mathf.Rad2Deg);
        }

        private void UpdateBullets(float dt)
        {
            for(int shot=0;shot<MaxBullets && playing;shot++)
            {
                if(!bulletActive[shot])continue;
                var previous=bulletPositions[shot];int kind=bulletWeapon[shot];
                if(kind==7)
                {
                    int nearest=NearestSegment(previous);
                    if(nearest>=0)
                    {
                        float speed=bulletVelocity[shot].magnitude;
                        bulletVelocity[shot]=Vector2.Lerp(bulletVelocity[shot].normalized,(SegmentPosition(nearest)-previous).normalized,dt*3f).normalized*speed;
                    }
                }
                float step=Mathf.Min(bulletRange[shot],bulletVelocity[shot].magnitude*dt);
                bulletPositions[shot]+=bulletVelocity[shot].normalized*step;
                bulletRange[shot]-=step;
                var point=bulletPositions[shot];
                if(kind==13 && combatTime>=bulletFuse[shot])
                {
                    hitFx?.Show(point,0f,false,true);
                    SplashDamage(shot,point,.1f,1f);SetBullet(shot,false);continue;
                }
                if(kind==9 && bulletBounces[shot]<3 && (point.x<.025f || point.x>.975f))
                {
                    bulletVelocity[shot].x*=-1;point.x=Mathf.Clamp(point.x,.025f,.975f);
                    bulletPositions[shot]=point;bulletBounces[shot]++;
                }
                // Sweep rather than sampling only the endpoint: rail/laser must not tunnel through shells.
                int hit;
                while(kind!=13 && playing && (hit=FindSweptHit(previous,point,bulletHits[shot],kind==14 ? .045f : 0f))>=0)
                {
                    int id=PackId(hit);var impact=SegmentPosition(hit);
                    bulletHits[shot]|=1UL<<id;
                    if(kind==10){poisonUntil[id]=combatTime+3f;poisonDps[id]=Mathf.Max(poisonDps[id],bulletDamage[shot]);}
                    if(kind==12){gravityPoint=impact;gravityUntil=combatTime+3f;}
                    DamageSegment(hit,bulletDamage[shot],bulletCritical[shot],kind);
                    if(kind==11)vulnerableUntil[id]=combatTime+3f;
                    if(kind==8)slowUntil=combatTime+1.8f;
                    var spec=DLWCorrosionArcadeWeapons.Get((DLWArcadeWeaponKind)kind);
                    if(kind==6 && packState.RemainingCount>0)StartTeslaChain(impact,bulletDamage[shot],bulletCritical[shot],bulletHits[shot]);
                    else if(playing && spec.Splash>0f)
                    {
                        int chains=1;
                        for(int jump=0;jump<chains && playing;jump++)
                        {
                            float radius=spec.Splash;
                            int index=NearestSplashTarget(impact,radius,bulletHits[shot]);if(index<0)break;
                            bulletHits[shot]|=1UL<<PackId(index);
                            DamageSegment(index,bulletDamage[shot]*.35f,bulletCritical[shot],kind);
                        }
                    }
                    if(--bulletPierce[shot]<=0){SetBullet(shot,false);break;}
                }
                if(point.x<0f || point.x>1f || point.y>.995f || point.y<0f || bulletRange[shot]<=0f)SetBullet(shot,false);
                if(bulletActive[shot])StyleProjectile(shot);
            }
        }

        private float PixelDistance(Vector2 a,Vector2 b)
        {
            var delta=a-b;delta.y*=playfield.rect.height/Mathf.Max(1f,playfield.rect.width);return delta.magnitude;
        }

        private int NearestSegment(Vector2 point)
        {
            int nearest=-1;float distance=float.MaxValue;
            for(int i=1;i<segmentCount;i++)
            {
                if(!BodyVisible(i))continue;
                float d=PixelDistance(point,SegmentPosition(i));if(d<distance){distance=d;nearest=i;}
            }
            return nearest;
        }

        private void SplashDamage(int shot,Vector2 point,float radius,float factor)
        {
            ulong touched=0;
            for(int target=0;target<2 && playing;target++)
            {
                int i=NearestSplashTarget(point,radius,touched);if(i<0)break;
                touched|=1UL<<PackId(i);
                DamageSegment(i,bulletDamage[shot]*factor*(target==0 ? 1f : .35f),bulletCritical[shot],bulletWeapon[shot]);
            }
        }

        private int NearestSplashTarget(Vector2 point,float radius,ulong excluded)
        {
            int nearest=-1;float distance=radius;
            for(int i=1;i<segmentCount;i++)
            {
                if(!BodyVisible(i) || (excluded&(1UL<<PackId(i)))!=0)continue;
                float d=PixelDistance(point,SegmentPosition(i));if(d>distance)continue;
                distance=d;nearest=i;
            }
            return nearest;
        }

        private void StartTeslaChain(Vector2 origin,float damage,bool critical,ulong visited)
        {
            int slot=nextTeslaChain;
            for(int i=0;i<teslaChains.Length;i++)if(!teslaChains[i].Active){slot=i;break;}
            nextTeslaChain=(slot+1)%teslaChains.Length;
            teslaChains[slot]=new TeslaChain{Active=true,Critical=critical,Origin=origin,Visited=visited,Damage=damage*.6f,Remaining=3,NextAt=combatTime+.09f};
        }

        private int PickTeslaTarget(Vector2 origin,ulong visited)
        {
            const float radius=.16f;
            for(int pack=0;pack<teslaTargets.Length;pack++){teslaTargets[pack]=-1;teslaDistances[pack]=radius;}
            for(int index=1;index<segmentCount;index++)
            {
                int pack=PackId(index);if(!BodyVisible(index) || (visited&(1UL<<pack))!=0)continue;
                float distance=PixelDistance(origin,SegmentPosition(index));if(distance>teslaDistances[pack])continue;
                teslaTargets[pack]=index;teslaDistances[pack]=distance;
            }
            // Sample packs, not their five members: a large visible fragment cannot bias all hops to itself.
            int chosen=-1,candidates=0;
            for(int pack=0;pack<teslaTargets.Length;pack++)
            {
                if(teslaTargets[pack]<0 || !packState.IsAlive(pack))continue;
                if(UnityEngine.Random.Range(0,++candidates)==0)chosen=teslaTargets[pack];
            }
            return chosen;
        }

        private void UpdateTeslaChains()
        {
            for(int slot=0;slot<teslaChains.Length && playing;slot++)
            {
                var chain=teslaChains[slot];
                if(!chain.Active || combatTime<chain.NextAt)continue;
                int target=PickTeslaTarget(chain.Origin,chain.Visited);
                if(target<0 || !DLWArcadePackRules.TryMarkChainTarget(ref chain.Visited,PackId(target)))
                {chain.Active=false;teslaChains[slot]=chain;continue;}
                Vector2 point=SegmentPosition(target);
                teslaArcs.Show(chain.Origin,point,chain.Critical);
                DLWCorrosionArcadeAudio.TeslaJump(gameObject);
                chain.Origin=point;chain.Remaining--;chain.NextAt=combatTime+.09f;
                float damage=chain.Damage;chain.Damage*=.85f;chain.Active=chain.Remaining>0;
                teslaChains[slot]=chain;
                DamageSegment(target,damage,chain.Critical,6);
            }
        }

        private int FindSweptHit(Vector2 from,Vector2 to,ulong hitMask,float extraRadius=0f)
        {
            float aspect=playfield.rect.height/Mathf.Max(1f,playfield.rect.width);
            from.y*=aspect;to.y*=aspect;var line=to-from;
            int hit=-1;float first=float.MaxValue;
            for(int i=1;i<segmentCount;i++)
            {
                if((hitMask&(1UL<<PackId(i)))!=0 || !BodyVisible(i))continue;
                var center=SegmentPosition(i);center.y*=aspect;
                float t=line.sqrMagnitude<.000001f ? 0f : Mathf.Clamp01(Vector2.Dot(center-from,line)/line.sqrMagnitude);
                float radius=SegmentWidth()*.447f+extraRadius;
                if((center-from-line*t).sqrMagnitude>radius*radius || t>=first)continue;
                first=t;hit=i;
            }
            return hit;
        }

        private int PackId(int index) => DLWArcadePackRules.PackIdForSegment(index,segmentCount,segmentIds);
        private bool BodyRenderable(int index) => index>0 && index<segmentCount && wormTravel+recoilOffset[index]-index*SegmentWidth()>=DLWWormArcadeLevels.SpawnTravel;
        private bool BodyVisible(int index)
        {
            if(!BodyRenderable(index))return false;
            var point=SegmentPosition(index);
            return point.x>=0f && point.x<=1f && point.y>=0f && point.y<=1f;
        }
        private int FirstMember(int pack)
        {
            for(int i=1;i<segmentCount;i++)if(PackId(i)==pack)return i;
            return -1;
        }
        private int FirstAlivePack()
        {
            for(int pack=0;pack<DLWArcadePackRules.PackCount;pack++)if(packState.IsAlive(pack))return pack;
            return 0;
        }
        private static readonly Color[] PackColors={
            new Color(.84f,.91f,.70f),new Color(.66f,.87f,.83f),new Color(.84f,.85f,.57f),new Color(.95f,.76f,.51f),
            new Color(.63f,.85f,.61f),new Color(.69f,.77f,.87f),new Color(.78f,.71f,.87f),new Color(.66f,.73f,.73f),
            new Color(.80f,.70f,.53f),new Color(.84f,.88f,.79f)};
        private static Color PackTint(int type) => PackColors[Mathf.Clamp(type,0,PackColors.Length-1)];

        private void DamageSegment(int index,float damage,bool critical,int weapon=0)
        {
            int pack=PackId(index);if(pack<0 || !packState.IsAlive(pack))return;
            if(vulnerableUntil[pack]>combatTime)damage*=1.25f;
            var result=packState.Hit(pack,damage,weapon);
            if(result.Applied<=0f)return;
            var position=SegmentPosition(index);
            // All five shells flash and share one pool; the protected head never joins that pool.
            for(int member=1;member<segmentCount;member++)if(PackId(member)==pack)hitUntil[member]=Time.unscaledTime+.12f;
            if(BodyVisible(index))hitFx?.Show(position,result.Applied,critical,result.Destroyed);
            bool changedTarget=focusedPackId!=pack;focusedPackId=pack;
            if(!result.Destroyed)
            {
                DLWCorrosionArcadeAudio.Hit(gameObject);
                if(changedTarget || combatTime>=nextPackHudAt){nextPackHudAt=combatTime+.12f;UpdateHud();}
                return;
            }
            DLWCorrosionArcadeAudio.Break(gameObject);
            int start=FirstMember(pack),end=start;
            while(end<segmentCount && PackId(end)==pack)end++;
            int removed=end-start;
            for(int member=start;member<end;member++)if(member!=index && BodyVisible(member))hitFx?.Show(SegmentPosition(member),0f,false,true);
            segmentCount=DLWArcadePackRules.Collapse(segmentIds,recoilOffset,hitUntil,segmentCount,start,removed,ref wormTravel,SegmentWidth());
            score+=100+(pack+1)*10;
            pendingWeaponOffer=result.Reward==DLWArcadePackReward.Weapon;
            bool cardDrop=result.Reward!=DLWArcadePackReward.None;
            if(packState.RemainingCount==0){segmentCount=0;nodeDropQueued=false;WinLevel();return;}
            LayoutWorm();UpdateHud();
            if(cardDrop){resumeWaveAfterUpgrade=true;ShowUpgrades();}
        }
    }
}
