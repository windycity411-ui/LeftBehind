#include "../../Source/LeftBehind/Public/LBSceneState.h"
#include <cassert>
int main(){
    for(int d=1;d<=120;d++) for(int mask=0;mask<8;mask++){
        auto p=LBScene::Evaluate(d,12,false,false,false,mask&1,mask&2,mask&4);
        assert(p.powered==(mask!=1));
        assert(p.season==(d<=20||d>110?3:d<=50?0:d<=80?1:2));
        auto q=LBScene::Evaluate(d,21,false,true,false,false,false,false);
        assert(q.sky<p.sky && q.humidity>p.humidity && q.temperature<p.temperature);
    }
}
