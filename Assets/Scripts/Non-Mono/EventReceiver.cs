using UnityEngine;
using System.Collections;

namespace Assets.Scripts
{
	public interface EventReceiver
	{
		public void ReceiveEvent(GameEvent e);
	}
}