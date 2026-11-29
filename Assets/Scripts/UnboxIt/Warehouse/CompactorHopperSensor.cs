using UnityEngine;

namespace UnboxIt
{
    public class CompactorHopperSensor : MonoBehaviour
    {
        private ScrapCompactor _compactor;

        public void Initialize(ScrapCompactor compactor)
        {
            _compactor = compactor;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_compactor == null) return;
            if (other.TryGetComponent(out ScrapItem scrap) && !scrap.IsConsumed && !scrap.IsBeingCarried)
            {
                _compactor.TryFeedScrap(scrap);
                return;
            }

            UnboxingCrate crate = other.GetComponentInParent<UnboxingCrate>();
            if (crate != null && crate.IsEmptyReadyToDiscard && !crate.IsBeingCarried && !crate.IsDestroyedOrConsumed)
            {
                _compactor.TryFeedEmptyCrate(crate);
                return;
            }

            PeeledWasteStrip strip = other.GetComponentInParent<PeeledWasteStrip>();
            if (strip != null && !strip.IsConsumed && !strip.IsBeingCarried)
            {
                _compactor.TryFeedWasteStrip(strip);
            }
        }
    }
}
