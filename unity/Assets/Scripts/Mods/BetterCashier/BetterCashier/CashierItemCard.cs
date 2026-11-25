using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterCashier;

internal sealed class CashierItemCard : MonoBehaviour
{
	public GameItem Item;

	public TabletListRow Row;

	public TextMeshProUGUI Name;

	public TextMeshProUGUI Count;

	public TextMeshProUGUI Unit;

	public TextMeshProUGUI Total;

	public TextMeshProUGUI Profit;

	public Image Border;

	public LayoutElement Layout;

	public bool Refused;

	public string RefusalText;

	public long ShownUnit;

	public bool ShownRefused;

	public void SetSelected(bool selected)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)Border != (Object)null)
		{
			((Graphic)Border).color = (selected ? TabletStyle.GREEN : TabletStyle.INK);
		}
	}
}
