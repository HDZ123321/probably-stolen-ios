using System.Collections.Generic;
using System.Reflection;

namespace AppraisalAssistant;

internal static class SnapshotSafety
{
	private static readonly Dictionary<string, string> Expected = MakeExpected();

	private static bool? verified;

	internal static bool Verified()
	{
		if (verified.HasValue)
		{
			return verified.Value;
		}
		try
		{
			bool? flag;
			if (typeof(GameItemFunc).TypeInitializer != null || typeof(GridShapeBuilder).TypeInitializer != null || typeof(TagSystem).TypeInitializer != null)
			{
				flag = (verified = false);
				return flag.Value;
			}
			List<MethodBase> list = new List<MethodBase>(typeof(GameItem).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(GameItem).GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(GameItemFunc).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(GameItemFunc).GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(GridShapeBuilder).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(GridShapeBuilder).GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(TagSystem).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			list.AddRange(typeof(TagSystem).GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));
			int num = 0;
			foreach (MethodBase item in list)
			{
				if (Expected.TryGetValue(SemanticMethod.Signature(item), out var value))
				{
					if (SemanticMethod.Fingerprint(item, out var _) != value)
					{
						flag = (verified = false);
						return flag.Value;
					}
					num++;
				}
			}
			flag = (verified = num == Expected.Count);
			return flag.Value;
		}
		catch
		{
			bool? flag = (verified = false);
			return flag.Value;
		}
	}

	private static Dictionary<string, string> MakeExpected()
	{
		return new Dictionary<string, string>
		{
			["Assembly-CSharp:GameItem::.ctor|False|33|False|False(bcl:System.String,Assembly-CSharp:PixelWindow)->ctor"] = "m6GLJ7+bYyt8+fLqu8HYenEZphy9krIteLDXL9DmWLc=",
			["Assembly-CSharp:GameItem::get_contentWindow|False|33|False|False()->Assembly-CSharp:PixelWindow"] = "Dio2CJogKYBiRkAVWeZiGVXs60OzkBxCEQ1e2KH93c8=",
			["Assembly-CSharp:GameItem::get_shape|False|33|False|False()->Assembly-CSharp:GridShape"] = "trLW1U16flfM/zLKODohNtRh4bpGqDE1rfToKGVNtN8=",
			["Assembly-CSharp:GameItem::set_bonusAccuracy|False|33|True|True(bcl:System.Int32)->bcl:System.Void"] = "1jpTtS2Q8Fi9y+CS2lV4UYuES6wjWB+d84DLLAmexL0=",
			["Assembly-CSharp:GameItem::set_canUseOutsideCombat|False|33|False|False(bcl:System.Boolean)->bcl:System.Void"] = "9193nSaowT5dEdRGDbHQTdttwDB/tRf0qP02KE95qEY=",
			["Assembly-CSharp:GameItem::set_contentWindow|False|33|False|False(Assembly-CSharp:PixelWindow)->bcl:System.Void"] = "HALWNKqzNTD7LuSrwDfZ9RRKl2c7P4oaP2zpMbaTRiQ=",
			["Assembly-CSharp:GameItem::set_effects|False|33|True|True(bcl:System.Collections.Generic.List`1<Assembly-CSharp:CombatAbilityEffect>)->bcl:System.Void"] = "rmXqtEXYQmxpZLjb7zuPzLGoeYPwB5KRrZm5GIbuLkk=",
			["Assembly-CSharp:GameItem::set_flavorText|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "eDP69mILaxIez0klSBlMDVfSOqDiPiqg3uldG39vvDE=",
			["Assembly-CSharp:GameItem::set_identifier|False|33|True|True(bcl:System.String)->bcl:System.Void"] = "4TeA/qUtyuyI8udYgnvuqVDa+P2izuG/7MKfpWXcn+k=",
			["Assembly-CSharp:GameItem::set_longDescription|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "LcnmpvFya2xuyWXyE3+oHzc7KY26cXBAcRvI+IlA3rI=",
			["Assembly-CSharp:GameItem::set_modifiedShape|False|33|False|False(Assembly-CSharp:GridShape)->bcl:System.Void"] = "u7xYCgXYsDmA6S7P6sMrwoVlpIZtrKxAtPPozRBeiqY=",
			["Assembly-CSharp:GameItem::set_modifiedState|False|33|False|False(Assembly-CSharp:TagSystem)->bcl:System.Void"] = "n+aLqlBmZBVgH/PPLhooo+Yh1twEZO+mdc7Wd3vJvZA=",
			["Assembly-CSharp:GameItem::set_name|False|33|True|False(bcl:System.String)->bcl:System.Void"] = "VvHadptyZ9Xz6VTDImWLd6lpu9998L9s+uvUPDikwhc=",
			["Assembly-CSharp:GameItem::set_shape|False|33|False|False(Assembly-CSharp:GridShape)->bcl:System.Void"] = "NBSGOYr9vwKKbVezSOEZJLl8AZg8Xi1Jfwr84mmz+xQ=",
			["Assembly-CSharp:GameItem::set_shortDescription|False|33|True|True(bcl:System.String)->bcl:System.Void"] = "ahMNmwHB82OVy9lgCLcv2DJTphJOp0simR4MaUFLc34=",
			["Assembly-CSharp:GameItem::set_soundActivate|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "0HdAGVAqxSahZz0T0X8ktCgrQ+rxdqmoVvaqA3yG8dI=",
			["Assembly-CSharp:GameItem::set_soundContainerOpen|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "nAer5Do5gyq4H69e7o805B5quXzR/ob/QXClkgCDnFA=",
			["Assembly-CSharp:GameItem::set_soundDragEnd|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "Rh7A3+c/oKYCAx60N4ORugjp1UlAGkpMmLtlrme23/4=",
			["Assembly-CSharp:GameItem::set_soundDragStart|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "FNq59VDATU0Oy+qOoplrd7svKgq4gfPU37m28quF7s4=",
			["Assembly-CSharp:GameItem::set_soundExamineOpen|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "O7CC1Exu5bjseFTobhnBTCWHqoVVc3J37jrNl85tIdY=",
			["Assembly-CSharp:GameItem::set_soundSelect|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "Ij1q271bmWOCBcyurglDw8crnvGmhk/FTGoYP9izamw=",
			["Assembly-CSharp:GameItem::set_soundToggle|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "y0NbKK6POgfel8kW0kI1ryX2Xf+GdnKYVl4F5wiCsbA=",
			["Assembly-CSharp:GameItem::set_soundUse|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "q65+o4ivDSxbLgucqX3XFNzEM1NLOzh5GJBuuchJbuk=",
			["Assembly-CSharp:GameItem::set_spriteAtlasPath|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "tanZaDpjwZjWFJ+lKYYVj45eUpXlWsGJAtIBRVAZMoo=",
			["Assembly-CSharp:GameItem::set_spritePath|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "vhjFLrmQ0zjCzSgvmCqook+FXAZ8B0TnRybwJPKqBpM=",
			["Assembly-CSharp:GameItem::set_state|False|33|False|False(Assembly-CSharp:TagSystem)->bcl:System.Void"] = "2OdEv9s24OW9tcgoW4WSEawc/KnmQr9tbm1bnP2UC1k=",
			["Assembly-CSharp:GameItem::set_triggerOverwatch|False|33|True|True(bcl:System.Boolean)->bcl:System.Void"] = "Wgpz6EK+WEV52zIofU+jeMY26s3tam4AUbjs1gIPLXc=",
			["Assembly-CSharp:GameItem::set_unitCount|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "FwtS01kDr3jwWJYwNCe7hZ8NH+hTU19GIMNNIyHVjrM=",
			["Assembly-CSharp:GameItem::set_unitValue|False|33|False|False(bcl:System.Int64)->bcl:System.Void"] = "WTY5iT4eknPiaDSJIrx0QwdKidUMCYV7IT2V2uH6Om0=",
			["Assembly-CSharp:GameItemFunc::.ctor|False|33|False|False()->ctor"] = "2lf4Eu6jIJsGF3URkyJKiYaxFW09E50s+qcDUBB5ijQ=",
			["Assembly-CSharp:GameItemFunc::get_onSlotAddItemFunc|False|33|False|False()->bcl:System.Action`3<Assembly-CSharp:GameItem,Assembly-CSharp:GameInventory,Assembly-CSharp:SlotMarker>"] = "rlENSasTNnnq4Glgp0XHfnXvVF0uIexP4IV2VDImj0M=",
			["Assembly-CSharp:GameItemFunc::set_onSlotAddItemFunc|False|33|False|False(bcl:System.Action`3<Assembly-CSharp:GameItem,Assembly-CSharp:GameInventory,Assembly-CSharp:SlotMarker>)->bcl:System.Void"] = "boFmQ7wyYNHrRFGJm667KtZhn/gBLAu8nQCK4e3oks4=",
			["Assembly-CSharp:GridShapeBuilder::.ctor|False|33|False|False(Assembly-CSharp:GridShapeBuilder)->ctor"] = "PCFB+0sphD2JPREtM+8Laiu9a/MVJ/+sg+3rg2Djg/w=",
			["Assembly-CSharp:GridShapeBuilder::.ctor|False|33|False|False(bcl:System.Int32,bcl:System.Int32)->ctor"] = "USDlEOMczevRCfo1BIBKG31H3iYdSYXHbAeQowJ9EGk=",
			["Assembly-CSharp:GridShapeBuilder::Clone|False|33|True|True()->Assembly-CSharp:GridShape"] = "l8YLHlgZl4frfnqyb22S4p91XIJKh1kHQIqzboV0f80=",
			["Assembly-CSharp:GridShapeBuilder::SetTransform|False|33|False|False(bcl:System.Int32,bcl:System.Int32,bcl:System.Boolean,bcl:System.Int32)->Assembly-CSharp:GridShapeBuilder"] = "oa32eJDKVXLru0hgCXXcak6cYuLD1tc8AAhXo8L1hlU=",
			["Assembly-CSharp:GridShapeBuilder::Set|False|33|False|False(Assembly-CSharp:GridShapeBuilder)->Assembly-CSharp:GridShapeBuilder"] = "TRJM3aRaiaMIZGgcErvsuWssymQ+o0L5/9phKcIuDCE=",
			["Assembly-CSharp:GridShapeBuilder::get_flipped|False|33|True|True()->bcl:System.Boolean"] = "jJM1b3QTGHg/9+mkAoyidg0gBKI0TXXXFrQ4QgjJ/Lk=",
			["Assembly-CSharp:GridShapeBuilder::get_height|False|33|True|True()->bcl:System.Int32"] = "WH7eMqgKJdDKbGiBfE+RdXrYnVt3t25QI/FYZdwxEfM=",
			["Assembly-CSharp:GridShapeBuilder::get_minX|False|33|True|True()->bcl:System.Int32"] = "8nkLsf7OLb4NTZfxig2NFwwOW2TLfXFdSLbNz/7MhI8=",
			["Assembly-CSharp:GridShapeBuilder::get_minY|False|33|True|True()->bcl:System.Int32"] = "Sf3xdpSlZcO0nMgXMrXR4V4hfYIHetQ8GOu2dOvb5J8=",
			["Assembly-CSharp:GridShapeBuilder::get_orientation|False|33|True|True()->bcl:System.Int32"] = "eX5YquoB6IBFSWD1YJmMECRSh9O9xbydf3DRp5wjupc=",
			["Assembly-CSharp:GridShapeBuilder::get_width|False|33|True|True()->bcl:System.Int32"] = "iEvgallmgOgumKLva6cEJZcBQg9okMZprzK2/EEeUkI=",
			["Assembly-CSharp:GridShapeBuilder::set_flipped|False|33|False|False(bcl:System.Boolean)->bcl:System.Void"] = "xVrysbDELMCBbVKCrDEJau2znSTmCwDH9MGkYIyya3A=",
			["Assembly-CSharp:GridShapeBuilder::set_height|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "kDhqrNQYNS39lwJleKoPrpnwsIj5NggernGwF+PqqDI=",
			["Assembly-CSharp:GridShapeBuilder::set_minX|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "UEfDA8xbEvwK3DrpH68lp9B4W8sa2YGtiyEcQrlKflw=",
			["Assembly-CSharp:GridShapeBuilder::set_minY|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "E39UMMao/LMihWS7usNMuV+rVOgY8GRL2Oo2D1VU3x4=",
			["Assembly-CSharp:GridShapeBuilder::set_orientation|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "6Fse7w8F1HpsTOQEPLLxZaJstBEap0EX9NGS0XUCv/U=",
			["Assembly-CSharp:GridShapeBuilder::set_width|False|33|False|False(bcl:System.Int32)->bcl:System.Void"] = "FEpBSw2vLWTgZsZkIrYA4sG3aa9lLWvfudGNZGIpyHo=",
			["Assembly-CSharp:TagSystem::.ctor|False|33|False|False()->ctor"] = "pgyDrmvAAiON6s5QYmk8skxATzg7zbmMcCiEA5y/eKw=",
			["Assembly-CSharp:TagSystem::set_dict|False|33|False|False(bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>)->bcl:System.Void"] = "E2uO1EPyA7RRhH/wCYd/sgKYRlFgA4k6aHLi26zi0Fo="
		};
	}
}
