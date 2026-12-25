using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class NightVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    public enum Style { Plain, Gold, Card, Secondary, Tab }
    public Style style;
    public Image face, highlight, glyph;
    public TMP_Text label;
    public Sprite gold, amber, pressed, dark, secondary, card, hover, selected, disabled;
    public float duration=.2f;
    public float zoom=1.018f;
    public bool chosen;
    Button button;
    bool over, down, focus;
    Sequence tween;
    static readonly Color cream=new Color(1,.936f,.801f), ink=new Color(.14f,.065f,.035f);
    public void OnPointerEnter(PointerEventData e){over=true; if(button&&button.IsInteractable()&&style==Style.Plain&&EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject); Draw();}
    public void OnPointerExit(PointerEventData e){over=false;down=false;Draw();}
    public void OnPointerDown(PointerEventData e){down=true;Draw();}
    public void OnPointerUp(PointerEventData e){down=false;Draw();}
    public void OnSelect(BaseEventData e){focus=true;Draw();}
    public void OnDeselect(BaseEventData e){focus=false;Draw();}
    void OnEnable(){button=GetComponent<Button>(); Draw(true);}
    void OnDisable(){tween?.Kill();focus=over=down=false;}
    public void Draw(bool immediate=false)
    {
        if(!face)return;
        tween?.Kill();
        bool off=button&&!button.interactable;
        bool lit=!off&&(over||down||focus||chosen);
        bool plain=style==Style.Plain, primary=style==Style.Gold;
        face.sprite=primary?(off?disabled:down?pressed:gold):style==Style.Card?card:secondary;
        face.color=plain?Color.clear:Color.white;
        highlight.sprite=primary?amber:plain?hover:down?dark:selected;
        var color=off?new Color(.57f,.57f,.65f):primary?ink:lit?new Color(1,.88f,.54f):cream;
        float t=immediate?0:down?.09f:duration;
        var root=face.rectTransform.parent;
        tween=DOTween.Sequence().SetUpdate(true);
        tween.Join(root.DOScale(lit?(down?.976f:zoom):1,t));
        highlight.color=new Color(1,1,1,highlight.color.a);
        if(glyph)glyph.color=new Color(1,1,1,glyph.color.a);
        tween.Join(highlight.DOFade(lit&&!(primary&&down)?1:0,t));
        if(label){
            tween.Join(label.DOColor(color,t));
            tween.Join(label.rectTransform.DOAnchorPosX(plain?(lit?10:0):glyph&&glyph.enabled?24:0,t));
        }
        if(glyph&&glyph.enabled)tween.Join(glyph.DOFade(plain&&!lit?0:off?.4f:1,t));
        if(immediate)tween.Complete();
    }
}
