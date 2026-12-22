# App Store header (3840x1646), search results art (3840x2560) and the Google Play feature graphic, from the game's own models.
import sys, re
src=open('storecomp.py').read(); exec(src[:src.index("E='env/'")])
E='env/'; O='../out/store/'; import os; os.makedirs(O,exist_ok=True)
def art(out,W,H,k,y,sharkx,seed):
    # k: fish scale relative to height, y: hero baseline
    A=W/H; bed=[(E+'bed_reef',x/A/1.0,1.0+.30*k,.44*k,.42,4,.85) for x in np.arange(0,A+.6,.62*k*1.6)]
    front=[(E+'bed_reef',x/A,1.0+.36*k,.52*k,.04,0,.92) for x in np.arange(.2,A+.6,.62*k*1.7)]
    scene(out,W,H,'2fbfd6','0d6fb0','08266c',[
      (E+'reef_arch',.84,1.0,.50*k,.74,8,1),(E+'ruin',.30,.99,.46*k,.74,8,1),(E+'reef_b',.10,1.02,.44*k,.66,7,1)]+bed+[
      (E+'reef_a',.93,1.06,.40*k,.12,0,.95),(E+'reef_c',.06,1.06,.34*k,.14,0,.95)]+front+[
      ('key_shark',sharkx,y-.04*k,.98*k,.36,4,.95),
      ('key_mack',.70,y-.36*k,.20*k,.16,1,1),('key_mack',.765,y-.29*k,.18*k,.18,1,1),('key_mack',.735,y-.21*k,.17*k,.20,1,1),
      ('key_ember',.50,y,.80*k,0,0,1.05),
      ('key_sprat',.665,y-.02*k,.16*k,0,0,1),('key_sprat',.715,y-.10*k,.15*k,.02,0,1),('key_sprat',.725,y+.03*k,.14*k,.02,0,1),('key_sprat',.785,y-.04*k,.13*k,.05,0,1),
      (E+'coral_fan',.99,1.30,.60*k,0,22,.2),(E+'coral_branch',.01,1.28,.56*k,0,22,.2)],[],.34,seed,(.60,.55))
jobs={'header':lambda:art(O+'header_3840x1646.jpg',3840,1646,1.0,.92,.185,3),'search':lambda:art(O+'search_3840x2560.jpg',3840,2560,.80,.80,.165,5),'pc':lambda:art(O+'pc_feature.jpg',1920,1080,.62,1.0,.20,8),'feature':lambda:art(O+'feature_art.jpg',2048,1000,1.0,.93,.17,8)}
for j in sys.argv[1:]: jobs[j]()
