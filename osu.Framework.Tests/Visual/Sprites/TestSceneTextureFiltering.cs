// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.IO.Stores;
using osu.Framework.Platform;
using osu.Framework.Testing;

namespace osu.Framework.Tests.Visual.Sprites
{
    public partial class TestSceneTextureFiltering : TestScene
    {
        private TextureStore linear = null!;
        private TextureStore nearest = null!;

        [BackgroundDependencyLoader]
        private void load(IRenderer renderer, GameHost host, Game game)
        {
            linear = new TextureStore(
                renderer: renderer,
                store: host.CreateTextureLoaderStore(new NamespacedResourceStore<byte[]>(game.Resources, "Textures")),
                filteringMode: TextureFilteringMode.Linear
            );
            nearest = new TextureStore(
                renderer: renderer,
                store: host.CreateTextureLoaderStore(new NamespacedResourceStore<byte[]>(game.Resources, "Textures")),
                filteringMode: TextureFilteringMode.Nearest
            );
        }

        [SetUpSteps]
        public void Setup()
        {
            Child = new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions = new[] { new Dimension() },
                ColumnDimensions = new[] { new Dimension(), new Dimension() },
                Content = new[]
                {
                    new Drawable[]
                    {
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Padding = new MarginPadding(10),
                            Children = new Drawable[]
                            {
                                new SpriteText
                                {
                                    Text = "Linear",
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                                new Sprite
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    FillMode = FillMode.Fit,
                                    Texture = linear.Get("checkerboard-4x4"),
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                            },
                        },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Padding = new MarginPadding(10),
                            Children = new Drawable[]
                            {
                                new SpriteText
                                {
                                    Text = "Nearest",
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                                new Sprite
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    FillMode = FillMode.Fit,
                                    Texture = nearest.Get("checkerboard-4x4"),
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                            },
                        },
                    },
                }
            };
        }

        protected override void Dispose(bool isDisposing)
        {
            if (linear.IsNotNull())
                linear.Dispose();
            if (nearest.IsNotNull())
                nearest.Dispose();

            base.Dispose(isDisposing);
        }
    }
}
