[فارسی](./overview.fa.md)

# CatalogService Overview Spec

## Scope

- Service: `CatalogService`
- Port: `5267`
- API prefix: `v1/api`

## Responsibilities

- Provide stable catalog read APIs for products and related entities.
- Keep product data synchronized from provider caches.
- Expose product-level query endpoints used by frontend and basket flows.
- For the approximately 7,000-item non-paged Sepidar feed, catalog and derived-product cache warmups run every five minutes. The fallback snapshot is limited to fifteen minutes and is for storefront continuity only, never checkout authority.
- Authenticated Sepidar catalog reads allow up to 60 seconds because the provider's item feed can be slow.

## Feature Scope (This Change)

- Remove implicit product visibility filters so product queries return the full catalog; consumer services apply their own conditions.
- Add product lookup by product code.
- Add async export workflow endpoint for products without image with track ID.
- Add status polling and download endpoint for generated report.
- Run remote media resolution in background for all candidates to avoid false `0` image counts due candidate caps.
- Add CDC-based product change integration events (new product, updated product, and available product) published through EventBus.
- Keep CDC active on SQL Server Express through the `ChangeTracking` reader without relying on SQL Server CDC metadata.

- Add CDC-based product change integration events (new product and available product) published through EventBus.
- Resolve product media on paged reads when the media cache is cold, so product-list cards expose the same available images as product details.
- Keep CatalogService isolated from external notification providers.

## Last Updated

- 2026-08-25

- 2026-09-05
